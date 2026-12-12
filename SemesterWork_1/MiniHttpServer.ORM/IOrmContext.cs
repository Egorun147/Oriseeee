namespace MiniHttpServer.ORM;

public interface IOrmContext
{
    Task<IReadOnlyList<T>> GetAllAsync<T>(
        string tableName,
        CancellationToken cancellationToken = default)
        where T : class, new();

    Task<T?> GetByIdAsync<T>(
        string tableName,
        int id,
        CancellationToken cancellationToken = default)
        where T : class, new();

    Task<IReadOnlyList<T>> GetByIdsAsync<T>(
        string tableName,
        IEnumerable<int> ids,
        CancellationToken cancellationToken = default)
        where T : class, new();

    Task<IReadOnlyList<T>> FindAsync<T>(
        string tableName,
        string column,
        object? value,
        CancellationToken cancellationToken = default)
        where T : class, new();

    Task<IReadOnlyList<T>> WhereAsync<T>(
        string tableName,
        IReadOnlyDictionary<string, object?> conditions,
        string? orderBy = null,
        bool descending = false,
        CancellationToken cancellationToken = default)
        where T : class, new();

    Task<IReadOnlyList<T>> SearchAsync<T>(
        string tableName,
        IReadOnlyList<string> columns,
        string? text,
        IReadOnlyDictionary<string, object?>? conditions = null,
        string? orderBy = null,
        CancellationToken cancellationToken = default)
        where T : class, new();

    Task<int> InsertAsync<T>(
        string tableName,
        T entity,
        CancellationToken cancellationToken = default)
        where T : class;

    Task<int> InsertAndGetIdAsync<T>(
        string tableName,
        T entity,
        CancellationToken cancellationToken = default)
        where T : class;

    Task<int> UpdateAsync<T>(
        string tableName,
        int id,
        T entity,
        CancellationToken cancellationToken = default)
        where T : class;

    Task<int> DeleteAsync(
        string tableName,
        int id,
        CancellationToken cancellationToken = default);
}
