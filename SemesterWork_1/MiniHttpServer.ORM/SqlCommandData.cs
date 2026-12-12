namespace MiniHttpServer.ORM;

public class SqlCommandData
{
    public string Sql { get; }
    public Dictionary<string, object> Parameters { get; } = new();

    public SqlCommandData(string sql)
    {
        Sql = sql;
    }
}
