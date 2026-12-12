using ServerOris.ORM;

namespace ServerOris.Tests;

public class FakeOrmContext : IOrmContext
{
    public Dictionary<string, List<object>> Tables { get; } = new();
    public List<string> Calls { get; } = new();

    public Task<IReadOnlyList<T>> GetAllAsync<T>(string tableName, CancellationToken cancellationToken = default)
        where T : class, new()
    {
        Calls.Add("GetAll " + tableName);
        IReadOnlyList<T> result = Table(tableName).Cast<T>().ToList();
        return Task.FromResult(result);
    }

    public Task<T?> GetByIdAsync<T>(string tableName, int id, CancellationToken cancellationToken = default)
        where T : class, new()
    {
        Calls.Add($"GetById {tableName} {id}");
        T? item = Table(tableName).Cast<T>().FirstOrDefault(x => GetId(x) == id);
        return Task.FromResult(item);
    }

    public Task<int> InsertAsync<T>(string tableName, T entity, CancellationToken cancellationToken = default)
        where T : class
    {
        Calls.Add("Insert " + tableName);
        Table(tableName).Add(entity);
        return Task.FromResult(1);
    }

    public Task<int> UpdateAsync<T>(string tableName, int id, T entity, CancellationToken cancellationToken = default)
        where T : class
    {
        Calls.Add($"Update {tableName} {id}");
        return Task.FromResult(1);
    }

    public Task<int> DeleteAsync(string tableName, int id, CancellationToken cancellationToken = default)
    {
        Calls.Add($"Delete {tableName} {id}");
        int removed = Table(tableName).RemoveAll(x => GetId(x) == id);
        return Task.FromResult(removed);
    }

    private List<object> Table(string name)
    {
        if (!Tables.TryGetValue(name, out var table))
        {
            table = new List<object>();
            Tables[name] = table;
        }

        return table;
    }

    private static int GetId(object item)
    {
        return (int)item.GetType().GetProperty("Id")!.GetValue(item)!;
    }
}
