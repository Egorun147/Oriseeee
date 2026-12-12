using System.Data.Common;
using MiniHttpServer.ORM.Validation;
using Npgsql;

namespace MiniHttpServer.ORM;

public sealed class OrmContext : IOrmContext
{
    private readonly string connectionString;

    public OrmContext(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        this.connectionString = connectionString;
    }

    public Task<IReadOnlyList<T>> GetAllAsync<T>(string tableName, CancellationToken cancellationToken = default)
        where T : class, new()
    {
        return QueryAsync<T>(SqlBuilder.BuildSelectAll(tableName), cancellationToken);
    }

    public async Task<T?> GetByIdAsync<T>(string tableName, int id, CancellationToken cancellationToken = default)
        where T : class, new()
    {
        IReadOnlyList<T> result = await QueryAsync<T>(SqlBuilder.BuildSelectById(tableName, id), cancellationToken);
        if (result.Count == 0)
        {
            return null;
        }

        return result[0];
    }

    public async Task<IReadOnlyList<T>> GetByIdsAsync<T>(string tableName, IEnumerable<int> ids, CancellationToken cancellationToken = default)
        where T : class, new()
    {
        SqlCommandData data = SqlBuilder.BuildSelectByIds(tableName, ids);

        if (((int[])data.Parameters["@Ids"]).Length == 0)
        {
            return Array.Empty<T>();
        }

        return await QueryAsync<T>(data, cancellationToken);
    }

    public Task<IReadOnlyList<T>> FindAsync<T>(string tableName, string column, object? value, CancellationToken cancellationToken = default)
        where T : class, new()
    {
        var conditions = new Dictionary<string, object?> { [column] = value };
        return QueryAsync<T>(SqlBuilder.BuildSelectWhere(tableName, conditions), cancellationToken);
    }

    public Task<IReadOnlyList<T>> WhereAsync<T>(
        string tableName,
        IReadOnlyDictionary<string, object?> conditions,
        string? orderBy = null,
        bool descending = false,
        CancellationToken cancellationToken = default)
        where T : class, new()
    {
        return QueryAsync<T>(SqlBuilder.BuildSelectWhere(tableName, conditions, orderBy, descending), cancellationToken);
    }

    public Task<IReadOnlyList<T>> SearchAsync<T>(
        string tableName,
        IReadOnlyList<string> columns,
        string? text,
        IReadOnlyDictionary<string, object?>? conditions = null,
        string? orderBy = null,
        CancellationToken cancellationToken = default)
        where T : class, new()
    {
        return QueryAsync<T>(SqlBuilder.BuildSearch(tableName, columns, text, conditions, orderBy), cancellationToken);
    }

    public Task<int> InsertAsync<T>(string tableName, T entity, CancellationToken cancellationToken = default)
        where T : class
    {
        SqlCommandData data = SqlBuilder.BuildInsert(tableName, entity);
        EntityValidator.EnsureValid(entity);
        return ExecuteAsync(data, cancellationToken);
    }

    public async Task<int> InsertAndGetIdAsync<T>(string tableName, T entity, CancellationToken cancellationToken = default)
        where T : class
    {
        SqlCommandData data = SqlBuilder.BuildInsertReturningId(tableName, entity);
        EntityValidator.EnsureValid(entity);

        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using NpgsqlCommand command = CreateCommand(data, connection);
        object? id = await command.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt32(id);
    }

    public Task<int> UpdateAsync<T>(string tableName, int id, T entity, CancellationToken cancellationToken = default)
        where T : class
    {
        SqlCommandData data = SqlBuilder.BuildUpdate(tableName, id, entity);
        EntityValidator.EnsureValid(entity);
        return ExecuteAsync(data, cancellationToken);
    }

    public Task<int> DeleteAsync(string tableName, int id, CancellationToken cancellationToken = default)
    {
        return ExecuteAsync(SqlBuilder.BuildDelete(tableName, id), cancellationToken);
    }

    private async Task<IReadOnlyList<T>> QueryAsync<T>(SqlCommandData data, CancellationToken cancellationToken)
        where T : class, new()
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using NpgsqlCommand command = CreateCommand(data, connection);
        await using DbDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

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

        // Текст SQL и значения передаются драйверу отдельно.
        foreach (KeyValuePair<string, object> parameter in data.Parameters)
        {
            command.Parameters.AddWithValue(parameter.Key, parameter.Value);
        }

        return command;
    }
}
