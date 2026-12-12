using System.Data.Common;
using System.Globalization;
using System.Reflection;

namespace ServerOris.ORM;

public static class EntityMapper
{
    public static async Task<List<T>> MapAllAsync<T>(DbDataReader reader, CancellationToken cancellationToken = default)
        where T : class, new()
    {
        PropertyInfo[] properties = typeof(T)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.CanWrite && p.SetMethod?.IsPublic == true)
            .ToArray();

        var columns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < reader.FieldCount; i++)
        {
            columns[reader.GetName(i)] = i;
        }

        var result = new List<T>();

        while (await reader.ReadAsync(cancellationToken))
        {
            T entity = new();

            foreach (PropertyInfo property in properties)
            {
                if (!columns.TryGetValue(property.Name, out int index))
                {
                    continue;
                }

                object? value = await reader.IsDBNullAsync(index, cancellationToken) ? null : reader.GetValue(index);

                if (value == null && property.PropertyType.IsValueType &&
                    Nullable.GetUnderlyingType(property.PropertyType) == null)
                {
                    continue;
                }

                property.SetValue(entity, ConvertValue(value, property.PropertyType));
            }

            result.Add(entity);
        }

        return result;
    }

    public static object? ConvertValue(object? value, Type type)
    {
        if (value == null || value is DBNull)
        {
            return null;
        }

        Type targetType = Nullable.GetUnderlyingType(type) ?? type;

        if (targetType.IsInstanceOfType(value))
        {
            return value;
        }

        if (targetType.IsEnum)
        {
            return value is string text ? Enum.Parse(targetType, text, true) : Enum.ToObject(targetType, value);
        }

        return Convert.ChangeType(value, targetType, CultureInfo.InvariantCulture);
    }
}
