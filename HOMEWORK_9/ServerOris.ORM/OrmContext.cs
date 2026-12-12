using Npgsql;

namespace ServerOris.ORM;

public sealed class OrmContext : IOrmContext
{
    private readonly string connectionString;

    public OrmContext(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        this.connectionString = connectionString;
    }

    public async Task<IReadOnlyList<T>> GetAllAsync<T>(
        string tableName,
        CancellationToken cancellationToken = default)
        where T : class, new()
    {
        SqlCommandData data = SqlBuilder.BuildSelectAll(tableName);
        return await ReadRowsAsync<T>(data, cancellationToken);
    }

    public async Task<T?> GetByIdAsync<T>(
        string tableName,
        int id,
        CancellationToken cancellationToken = default)
        where T : class, new()
    {
        SqlCommandData data = SqlBuilder.BuildSelectById(tableName, id);
        List<T> rows = await ReadRowsAsync<T>(data, cancellationToken);
        if (rows.Count == 0)
        {
            return null;
        }

        return rows[0];
    }

    public Task<int> InsertAsync<T>(
        string tableName,
        T entity,
        CancellationToken cancellationToken = default)
        where T : class
    {
        return ExecuteAsync(SqlBuilder.BuildInsert(tableName, entity), cancellationToken);
    }

    public Task<int> UpdateAsync<T>(
        string tableName,
        int id,
        T entity,
        CancellationToken cancellationToken = default)
        where T : class
    {
        return ExecuteAsync(SqlBuilder.BuildUpdate(tableName, id, entity), cancellationToken);
    }

    public Task<int> DeleteAsync(
        string tableName,
        int id,
        CancellationToken cancellationToken = default)
    {
        return ExecuteAsync(SqlBuilder.BuildDelete(tableName, id), cancellationToken);
    }

    private async Task<List<T>> ReadRowsAsync<T>(SqlCommandData data, CancellationToken cancellationToken)
        where T : class, new()
    {
        // Открываем соединение на время чтения и переводим строки базы в объекты T.
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using NpgsqlCommand command = CreateCommand(data, connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await EntityMapper.MapAllAsync<T>(reader, cancellationToken);
    }

    private async Task<int> ExecuteAsync(SqlCommandData data, CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using NpgsqlCommand command = CreateCommand(data, connection);

        return await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static NpgsqlCommand CreateCommand(SqlCommandData data, NpgsqlConnection connection)
    {
        var command = new NpgsqlCommand(data.Sql, connection);

        // Значения передаём отдельно от текста SQL.
        foreach (KeyValuePair<string, object> parameter in data.Parameters)
        {
            command.Parameters.AddWithValue(parameter.Key, parameter.Value);
        }

        return command;
    }
}
