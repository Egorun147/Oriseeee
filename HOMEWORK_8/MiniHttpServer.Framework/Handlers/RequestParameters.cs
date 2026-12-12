using System.Collections.Specialized;
using System.Globalization;
using System.Net;
using System.Reflection;

namespace ServerOris.Framework.Handlers;

internal static class RequestParameters
{
    public static Dictionary<string, string> Parse(NameValueCollection query, string? body)
    {
        var values = new Dictionary<string, string>();
        foreach (string? key in query.AllKeys)
        {
            if (key != null)
            {
                values[key] = query[key] ?? "";
            }
        }

        if (body == null)
        {
            return values;
        }

        // Значения из формы перекрывают одноимённые значения из адреса.
        foreach (string field in body.Split('&'))
        {
            string[] pair = field.Split('=', 2);
            if (pair.Length == 2)
            {
                values[WebUtility.UrlDecode(pair[0])] = WebUtility.UrlDecode(pair[1]);
            }
        }
        return values;
    }

    public static object?[] BuildArguments(MethodInfo method, Dictionary<string, string> values)
    {
        var parameters = method.GetParameters();
        var arguments = new object?[parameters.Length];
        for (int i = 0; i < parameters.Length; i++)
        {
            values.TryGetValue(parameters[i].Name!, out string? value);
            Type type = parameters[i].ParameterType;
            if (type == typeof(string))
            {
                arguments[i] = value ?? "";
                continue;
            }
            Type? underlyingType = Nullable.GetUnderlyingType(type);
            if (string.IsNullOrEmpty(value))
            {
                if (underlyingType == null)
                {
                    arguments[i] = Activator.CreateInstance(type);
                }
                continue;
            }
            arguments[i] = Convert.ChangeType(value, underlyingType ?? type, CultureInfo.InvariantCulture);
        }
        return arguments;
    }
}
