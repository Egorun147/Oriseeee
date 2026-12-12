using System.Data.Common;
using System.Globalization;
using System.Reflection;

namespace MiniHttpServer.ORM;

public static class EntityMapper
{
    public static async Task<List<T>> MapAllAsync<T>(DbDataReader reader, CancellationToken cancellationToken = default)
        where T : class, new()
    {
        var properties = new List<PropertyInfo>();
        foreach (PropertyInfo property in typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            MethodInfo? setter = property.SetMethod;
            if (setter != null && setter.IsPublic)
            {
                properties.Add(property);
            }
        }

        // Название колонки совпадает с именем свойства. В словаре хранится номер колонки.
        var columns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < reader.FieldCount; i++)
        {
            columns[reader.GetName(i)] = i;
        }

        var result = new List<T>();

        while (await reader.ReadAsync(cancellationToken))
        {
            T entity = new T();

            foreach (PropertyInfo property in properties)
            {
                if (!columns.TryGetValue(property.Name, out int index))
                {
                    continue;
                }

                object? value = null;
                if (!await reader.IsDBNullAsync(index, cancellationToken))
                {
                    value = reader.GetValue(index);
                }

                // SQL NULL не записываем в обычный int, bool и другие типы без «?».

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
            if (value is string text)
            {
                return Enum.Parse(targetType, text, true);
            }

            return Enum.ToObject(targetType, value);
        }

        return Convert.ChangeType(value, targetType, CultureInfo.InvariantCulture);
    }
}
