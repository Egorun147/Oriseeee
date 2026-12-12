using System.Reflection;
using System.Text.RegularExpressions;

namespace ServerOris.ORM;

public static class SqlBuilder
{
    public static string EscapeIdentifier(string identifier)
    {
        if (string.IsNullOrWhiteSpace(identifier) ||
            !Regex.IsMatch(identifier, @"^[A-Za-z_][A-Za-z0-9_]*$"))
        {
            throw new ArgumentException("Недопустимое имя SQL-идентификатора.", nameof(identifier));
        }

        return $"\"{identifier}\"";
    }

    public static SqlCommandData BuildSelectAll(string tableName)
    {
        return new SqlCommandData($"SELECT * FROM {EscapeIdentifier(tableName)}");
    }

    public static SqlCommandData BuildSelectById(string tableName, int id)
    {
        var command = new SqlCommandData($"SELECT * FROM {EscapeIdentifier(tableName)} WHERE \"Id\" = @Id");
        command.Parameters["@Id"] = id;
        return command;
    }

    public static SqlCommandData BuildInsert<T>(string tableName, T entity) where T : class
    {
        ArgumentNullException.ThrowIfNull(entity);

        PropertyInfo[] properties = GetColumns(typeof(T));
        string table = EscapeIdentifier(tableName);
        string columns = string.Join(", ", properties.Select(p => EscapeIdentifier(p.Name)));
        string values = string.Join(", ", properties.Select(p => "@" + p.Name));

        var command = new SqlCommandData($"INSERT INTO {table} ({columns}) VALUES ({values})");
        AddParameters(command, properties, entity);
        return command;
    }

    public static SqlCommandData BuildUpdate<T>(string tableName, int id, T entity) where T : class
    {
        ArgumentNullException.ThrowIfNull(entity);

        PropertyInfo[] properties = GetColumns(typeof(T));
        string table = EscapeIdentifier(tableName);
        string set = string.Join(", ", properties.Select(p => $"{EscapeIdentifier(p.Name)} = @{p.Name}"));

        var command = new SqlCommandData($"UPDATE {table} SET {set} WHERE \"Id\" = @Id");
        AddParameters(command, properties, entity);
        command.Parameters["@Id"] = id;
        return command;
    }

    public static SqlCommandData BuildDelete(string tableName, int id)
    {
        var command = new SqlCommandData($"DELETE FROM {EscapeIdentifier(tableName)} WHERE \"Id\" = @Id");
        command.Parameters["@Id"] = id;
        return command;
    }

    public static PropertyInfo[] GetColumns(Type type)
    {
        PropertyInfo[] properties = type
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.CanRead && !p.Name.Equals("Id", StringComparison.OrdinalIgnoreCase))
            .ToArray();

        if (properties.Length == 0)
        {
            throw new ArgumentException($"У типа {type.Name} нет свойств для записи в таблицу.");
        }

        return properties;
    }

    private static void AddParameters<T>(SqlCommandData command, PropertyInfo[] properties, T entity)
    {
        foreach (PropertyInfo property in properties)
        {
            command.Parameters["@" + property.Name] = property.GetValue(entity) ?? DBNull.Value;
        }
    }
}
