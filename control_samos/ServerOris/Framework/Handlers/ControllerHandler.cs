using System.Net;
using System.Reflection;
using System.Text;
using ServerOris.Framework.Attributes;
using ServerOris.Framework.Http;

namespace ServerOris.Framework.Handlers;

class ControllerHandler : Handler
{
    private readonly string serverPath;

    public ControllerHandler(string serverPath)
    {
        this.serverPath = serverPath;
    }

    public override async Task HandleRequest(HttpListenerContext context)
    {
        HttpResult result;
        try
        {
            result = await Execute(context.Request);
        }
        catch (Exception exception)
        {
            Exception cause = exception is TargetInvocationException { InnerException: not null }
                ? exception.InnerException : exception;

            result = cause switch
            {
                ArgumentException => HttpResult.Error(400, cause.Message),
                KeyNotFoundException => HttpResult.Error(404, cause.Message),
                _ => HttpResult.Error(500, "Не удалось обработать запрос.")
            };

            if (result.StatusCode == 500)
            {
                Console.WriteLine("Ошибка обработки запроса: " + cause.GetType().Name);
            }
        }

        await WriteResponse(context, result);
    }

    private async Task<HttpResult> Execute(HttpListenerRequest request)
    {
        string path = request.Url!.LocalPath;
        if (!path.StartsWith(serverPath, StringComparison.Ordinal))
        {
            return HttpResult.Error(404, "Страница не найдена.");
        }

        string[] parts = path[serverPath.Length..].Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length is < 1 or > 2)
        {
            return HttpResult.Error(404, "Страница не найдена.");
        }

        string controllerRoute = parts[0];
        string actionRoute = parts.Length == 2 ? parts[1] : string.Empty;
        Type? controllerType = Assembly.GetExecutingAssembly().GetTypes()
            .FirstOrDefault(type => type.GetCustomAttribute<HttpControllerAttribute>()?.Route == controllerRoute);

        if (controllerType == null)
        {
            return HttpResult.Error(404, "Контроллер не найден.");
        }

        MethodInfo? action = controllerType.GetMethods()
            .FirstOrDefault(method => GetRoute(method, request.HttpMethod) == actionRoute);
        if (action == null)
        {
            return HttpResult.Error(404, "Маршрут не найден.");
        }

        var form = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (request.HttpMethod is "POST" or "PUT")
        {
            string? contentType = request.ContentType?.Split(';', 2)[0].Trim();
            if (!string.Equals(contentType, "application/x-www-form-urlencoded", StringComparison.OrdinalIgnoreCase))
            {
                return HttpResult.Error(400, "Ожидаются данные application/x-www-form-urlencoded.");
            }

            using var reader = new StreamReader(request.InputStream, request.ContentEncoding);
            string body = await reader.ReadToEndAsync();
            foreach (string field in body.Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                string[] pair = field.Split('=', 2);
                if (pair.Length == 2)
                {
                    form[WebUtility.UrlDecode(pair[0])] = WebUtility.UrlDecode(pair[1]);
                }
            }
        }

        ParameterInfo[] parameters = action.GetParameters();
        var arguments = new object?[parameters.Length];
        for (int index = 0; index < parameters.Length; index++)
        {
            string name = parameters[index].Name!;
            if (request.HttpMethod == "GET" || name == "id")
            {
                arguments[index] = request.QueryString[name];
            }
            else
            {
                string fieldName = name == "login" ? "email" : name;
                arguments[index] = form.GetValueOrDefault(fieldName);
            }
        }

        object? controller = Activator.CreateInstance(controllerType);
        object? value = action.Invoke(controller, arguments);
        if (value is HttpResult response)
        {
            return response;
        }
        if (value is string html)
        {
            return HttpResult.Html(html);
        }
        if (action.ReturnType == typeof(void))
        {
            return HttpResult.Redirect($"/{controllerRoute}/{actionRoute}");
        }

        return HttpResult.Error(500, "Неподдерживаемый ответ контроллера.");
    }

    private static string? GetRoute(MethodInfo method, string httpMethod)
    {
        return httpMethod switch
        {
            "GET" => method.GetCustomAttribute<GetAttribute>()?.Route,
            "POST" => method.GetCustomAttribute<PostAttribute>()?.Route,
            "PUT" => method.GetCustomAttribute<PutAttribute>()?.Route,
            _ => null
        };
    }

    private static async Task WriteResponse(HttpListenerContext context, HttpResult result)
    {
        HttpListenerResponse response = context.Response;
        try
        {
            response.StatusCode = result.StatusCode;
            if (result.Location != null)
            {
                response.RedirectLocation = result.Location;
            }
            if (result.StatusCode == 204)
            {
                response.ContentLength64 = 0;
                return;
            }

            response.ContentType = result.ContentType;
            byte[] buffer = Encoding.UTF8.GetBytes(result.Body);
            response.ContentLength64 = buffer.Length;
            if (context.Request.HttpMethod != "HEAD")
            {
                await response.OutputStream.WriteAsync(buffer);
            }
        }
        catch (IOException)
        {
            Console.WriteLine("Не удалось отправить ответ.");
        }
        catch (HttpListenerException)
        {
            Console.WriteLine("Клиент отключился.");
        }
        finally
        {
            response.Close();
        }
    }
}
