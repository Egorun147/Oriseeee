using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using MiniHttpServer.ORM.Validation;

namespace MiniHttpServer.ORM;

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

    public static string EscapeLike(string text)
    {
        return text.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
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

    public static SqlCommandData BuildSelectByIds(string tableName, IEnumerable<int> ids)
    {
        var command = new SqlCommandData($"SELECT * FROM {EscapeIdentifier(tableName)} WHERE \"Id\" = ANY(@Ids)");
        ArgumentNullException.ThrowIfNull(ids, "source");
        var uniqueIds = new List<int>();
        var seenIds = new HashSet<int>();
        foreach (int id in ids)
        {
            if (seenIds.Add(id))
            {
                uniqueIds.Add(id);
            }
        }

        command.Parameters["@Ids"] = uniqueIds.ToArray();
        return command;
    }

    public static SqlCommandData BuildSelectWhere(
        string tableName,
        IReadOnlyDictionary<string, object?> conditions,
        string? orderBy = null,
        bool descending = false)
    {
        ArgumentNullException.ThrowIfNull(conditions);

        var sql = new StringBuilder($"SELECT * FROM {EscapeIdentifier(tableName)}");
        var parameters = new Dictionary<string, object>();
        string where = BuildConditions(conditions, parameters);

        if (where.Length > 0)
        {
            sql.Append(" WHERE ").Append(where);
        }

        AppendOrderBy(sql, orderBy, descending);
        return Create(sql.ToString(), parameters);
    }

    public static SqlCommandData BuildSearch(
        string tableName,
        IReadOnlyList<string> columns,
        string? text,
        IReadOnlyDictionary<string, object?>? conditions = null,
        string? orderBy = null)
    {
        ArgumentNullException.ThrowIfNull(columns);

        var sql = new StringBuilder($"SELECT * FROM {EscapeIdentifier(tableName)}");
        var parameters = new Dictionary<string, object>();
        var parts = new List<string>();

        if (!string.IsNullOrWhiteSpace(text))
        {
            if (columns.Count == 0)
            {
                throw new ArgumentException("Не указаны колонки для поиска", nameof(columns));
            }

            var searchParts = new List<string>();
            foreach (string column in columns)
            {
                searchParts.Add($"{EscapeIdentifier(column)} ILIKE @Search");
            }
            
            parts.Add("(" + string.Join(" OR ", searchParts) + ")");
            parameters["@Search"] = "%" + EscapeLike(text.Trim()) + "%";
        }

        if (conditions != null)
        {
            string where = BuildConditions(conditions, parameters);
            if (where.Length > 0)
            {
                parts.Add(where);
            }
        }

        if (parts.Count > 0)
        {
            sql.Append(" WHERE ").Append(string.Join(" AND ", parts));
        }

        AppendOrderBy(sql, orderBy, false);
        return Create(sql.ToString(), parameters);
    }

    public static SqlCommandData BuildInsert<T>(string tableName, T entity) where T : class
    {
        ArgumentNullException.ThrowIfNull(entity);

        PropertyInfo[] properties = GetColumns(typeof(T));
        string table = EscapeIdentifier(tableName);
        var columnNames = new List<string>();
        var parameterNames = new List<string>();
        foreach (PropertyInfo property in properties)
        {
            columnNames.Add(EscapeIdentifier(property.Name));
            parameterNames.Add("@" + property.Name);
        }

        string columns = string.Join(", ", columnNames);
        string values = string.Join(", ", parameterNames);

        var command = new SqlCommandData($"INSERT INTO {table} ({columns}) VALUES ({values})");
        AddParameters(command, properties, entity);
        return command;
    }

    public static SqlCommandData BuildInsertReturningId<T>(string tableName, T entity) where T : class
    {
        SqlCommandData insert = BuildInsert(tableName, entity);
        var command = new SqlCommandData(insert.Sql + " RETURNING \"Id\"");

        foreach (var parameter in insert.Parameters)
        {
            command.Parameters[parameter.Key] = parameter.Value;
        }

        return command;
    }

    public static SqlCommandData BuildUpdate<T>(string tableName, int id, T entity) where T : class
    {
        ArgumentNullException.ThrowIfNull(entity);

        PropertyInfo[] properties = GetColumns(typeof(T));
        string table = EscapeIdentifier(tableName);
        var assignments = new List<string>();
        foreach (PropertyInfo property in properties)
        {
            assignments.Add($"{EscapeIdentifier(property.Name)} = @{property.Name}");
        }

        string set = string.Join(", ", assignments);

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
        // Id выдаёт база. Связанные объекты и свойства [NotMapped] в SQL не включаем.
        var properties = new List<PropertyInfo>();
        foreach (PropertyInfo property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (property.CanRead &&
                property.GetIndexParameters().Length == 0 &&
                !property.Name.Equals("Id", StringComparison.OrdinalIgnoreCase) &&
                !property.IsDefined(typeof(NotMappedAttribute), true) &&
                IsScalar(property.PropertyType))
            {
                properties.Add(property);
            }
        }

        if (properties.Count == 0)
        {
            throw new ArgumentException($"У типа {type.Name} нет свойств для записи в таблицу.");
        }

        return properties.ToArray();
    }

    public static bool IsScalar(Type type)
    {
        Type target = Nullable.GetUnderlyingType(type) ?? type;

        return target.IsPrimitive || target.IsEnum || target == typeof(string) || target == typeof(decimal) ||
               target == typeof(DateTime) || target == typeof(DateTimeOffset) || target == typeof(Guid) ||
               target == typeof(TimeSpan) || target == typeof(DateOnly) || target == typeof(byte[]);
    }

    private static string BuildConditions(IReadOnlyDictionary<string, object?> conditions, Dictionary<string, object> parameters)
    {
        var parts = new List<string>();
        int index = 0;

        foreach (var condition in conditions)
        {
            string column = EscapeIdentifier(condition.Key);

            if (condition.Value == null || condition.Value is DBNull)
            {
                parts.Add($"{column} IS NULL");
                continue;
            }

            string name = "@w" + index++;
            parts.Add($"{column} = {name}");
            parameters[name] = condition.Value;
        }

        return string.Join(" AND ", parts);
    }

    private static void AppendOrderBy(StringBuilder sql, string? orderBy, bool descending)
    {
        if (!string.IsNullOrWhiteSpace(orderBy))
        {
            sql.Append(" ORDER BY ").Append(EscapeIdentifier(orderBy));
            if (descending)
            {
                sql.Append(" DESC");
            }
            else
            {
                sql.Append(" ASC");
            }
        }
    }

    private static SqlCommandData Create(string sql, Dictionary<string, object> parameters)
    {
        var command = new SqlCommandData(sql);

        foreach (var parameter in parameters)
        {
            command.Parameters[parameter.Key] = parameter.Value;
        }

        return command;
    }

    private static void AddParameters<T>(SqlCommandData command, PropertyInfo[] properties, T entity)
    {
        foreach (PropertyInfo property in properties)
        {
            command.Parameters["@" + property.Name] = property.GetValue(entity) ?? DBNull.Value;
        }
    }
}
