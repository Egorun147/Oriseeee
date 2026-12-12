using System.Collections;
using System.Reflection;

namespace MiniTemplateEngine;

internal sealed class RenderContext
{
    private readonly object model;
    private readonly IReadOnlyDictionary<string, object?> variables;

    internal RenderContext(object model, IReadOnlyDictionary<string, object?>? variables = null)
    {
        this.model = model;
        this.variables = variables ?? new Dictionary<string, object?>(StringComparer.Ordinal);
    }

    internal RenderContext WithVariable(string name, object? value)
    {
        var local = new Dictionary<string, object?>(variables, StringComparer.Ordinal);
        local[name] = value;
        return new RenderContext(model, local);
    }

    internal object? Resolve(string path)
    {
        string[] parts = path.Split('.');
        if (!variables.TryGetValue(parts[0], out object? current) && !TryReadProperty(model, parts[0], out current))
        {
            if (parts.Length == 1 && model is not string and not decimal and not Enum && !model.GetType().IsPrimitive && model is not IEnumerable) throw new ArgumentException($"Свойство '{parts[0]}' не найдено в пути '{path}'.", nameof(path));
            current = model;
        }
        for (int index = 1; index < parts.Length; index++)
        {
            if (current is null) return null;
            if (!TryReadProperty(current, parts[index], out object? next)) throw new ArgumentException($"Свойство '{parts[index]}' не найдено в пути '{path}'.", nameof(path));
            current = next;
        }
        return current;
    }

    private static bool TryReadProperty(object instance, string name, out object? value)
    {
        if (instance is IDictionary dictionary && dictionary.Contains(name))
        {
            value = dictionary[name];
            return true;
        }
        for (Type? type = instance.GetType(); type != null; type = type.BaseType)
        {
            PropertyInfo? property = type.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            if (property == null || property.GetGetMethod(true) == null || property.GetIndexParameters().Length != 0) continue;
            value = property.GetValue(instance);
            return true;
        }
        value = null;
        return false;
    }
}
