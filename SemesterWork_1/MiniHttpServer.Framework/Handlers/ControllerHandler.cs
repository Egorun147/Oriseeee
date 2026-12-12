using System.Data.Common;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Authentication;
using MiniHttpServer.Framework.Controllers;
using MiniHttpServer.Framework.DependencyInjection;
using MiniHttpServer.Framework.Errors;
using MiniHttpServer.Framework.Results;

namespace MiniHttpServer.Framework.Handlers;

public enum AccessResult
{
    Allowed,
    Unauthenticated,
    Forbidden
}

public class ControllerHandler : Handler
{
    public const string LoginPath = "/auth/login";
    private const long MaxBodySize = 1024 * 1024;

    private readonly Assembly assembly;
    private readonly ServiceContainer controllers;
    private readonly ISessionService sessions;

    public ControllerHandler(Assembly assembly, ServiceContainer controllers, ISessionService sessions)
    {
        this.assembly = assembly;
        this.controllers = controllers;
        this.sessions = sessions;
    }

    public override async Task HandleRequest(HttpListenerContext context)
    {
        IHttpResult result;

        try
        {
            result = await ProcessAsync(context);
        }
        catch (TargetInvocationException exception) when (exception.InnerException != null)
        {
            result = MapException(exception.InnerException);
        }
        catch (Exception exception)
        {
            result = MapException(exception);
        }

        try
        {
            await result.ExecuteAsync(context);
        }
        catch (Exception exception) when (exception is HttpListenerException or ObjectDisposedException or InvalidOperationException or IOException)
        {
            Console.WriteLine("Не удалось отправить ответ: " + exception.Message);
        }
    }

    private async Task<IHttpResult> ProcessAsync(HttpListenerContext context)
    {
        HttpListenerRequest request = context.Request;
        (string Controller, string Action)? route = ParseRoute(request.Url!.AbsolutePath);

        if (route == null)
        {
            return new ErrorResult(404);
        }

        Type? controllerType = FindController(assembly, route.Value.Controller);
        if (controllerType == null)
        {
            return new ErrorResult(404);
        }

        MethodInfo? method = FindMethod(controllerType, request.HttpMethod, route.Value.Action);
        if (method == null)
        {
            return new ErrorResult(404);
        }

        string? sessionId = request.Cookies[BaseController.SessionCookieName]?.Value;
        UserSession? session = sessions.GetSession(sessionId);

        AccessResult access = CheckAccess(controllerType, method, session);
        if (access == AccessResult.Unauthenticated)
        {
            string redirectUrl = LoginPath;
            if (request.HttpMethod == "GET" || request.HttpMethod == "HEAD")
            {
                redirectUrl += "?returnUrl=" + Uri.EscapeDataString(request.Url.PathAndQuery);
            }

            return new RedirectResult(redirectUrl);
        }

        if (access == AccessResult.Forbidden)
        {
            return new ErrorResult(403, "У вас нет прав для просмотра этой страницы");
        }

        object?[] arguments;

        try
        {
            Dictionary<string, string> values = await ReadValuesAsync(request);
            arguments = BindArguments(method, values);
        }
        catch (Exception exception) when (exception is FormatException or ArgumentException or OverflowException or InvalidCastException or IOException)
        {
            return new ErrorResult(400, "Некорректные параметры запроса");
        }

        object controller = CreateRequestController(controllerType, context, session, sessionId);

        object? returnedValue = method.Invoke(controller, arguments);
        return await ToResultAsync(returnedValue);
    }

    private object CreateRequestController(Type controllerType, HttpListenerContext context, UserSession? session, string? sessionId)
    {
        object controller = controllers.CreateController(controllerType);
        if (controller is BaseController baseController)
        {
            baseController.Context = context;
            baseController.CurrentUser = session;
            baseController.Sessions = sessions;
            baseController.SessionId = null;
            if (session != null)
            {
                baseController.SessionId = sessionId;
            }
        }

        return controller;
    }

    public static IHttpResult MapException(Exception exception)
    {
        if (exception is HttpException httpException)
        {
            return new ErrorResult(httpException.StatusCode, httpException.Message);
        }

        if (exception is DbException || exception is SocketException || exception is TimeoutException)
        {
            Console.WriteLine("Ошибка базы данных: " + exception.Message);
            return new ErrorResult(503, "База данных временно недоступна, попробуйте позже");
        }

        Console.WriteLine("Ошибка: " + exception);
        return new ErrorResult(500, "Что-то пошло не так. Мы уже разбираемся");
    }

    public static (string Controller, string Action)? ParseRoute(string absolutePath)
    {
        string[] parts = (absolutePath ?? "").Split('/', StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length == 0)
        {
            return ("home", "index");
        }

        if (parts.Length == 1)
        {
            return (parts[0], "index");
        }

        if (parts.Length == 2)
        {
            return (parts[0], parts[1]);
        }

        return null;
    }

    public static AccessResult CheckAccess(Type controllerType, MethodInfo method, UserSession? session)
    {
        AuthorizeAttribute? controllerRule = controllerType.GetCustomAttribute<AuthorizeAttribute>(true);
        AuthorizeAttribute? methodRule = method.GetCustomAttribute<AuthorizeAttribute>(true);

        if (controllerRule == null && methodRule == null)
        {
            return AccessResult.Allowed;
        }

        if (session == null)
        {
            return AccessResult.Unauthenticated;
        }

        if (!HasRequiredRole(controllerRule, session) || !HasRequiredRole(methodRule, session))
        {
            return AccessResult.Forbidden;
        }

        return AccessResult.Allowed;
    }

    private static bool HasRequiredRole(AuthorizeAttribute? rule, UserSession session)
    {
        if (rule == null || string.IsNullOrWhiteSpace(rule.Role))
        {
            return true;
        }

        return session.IsInRole(rule.Role);
    }

    public static Type? FindController(Assembly assembly, string route)
    {
        foreach (Type type in assembly.GetTypes())
        {
            HttpControllerAttribute? attribute = type.GetCustomAttribute<HttpControllerAttribute>();

            if (attribute != null && !type.IsAbstract && attribute.Route.Equals(route, StringComparison.OrdinalIgnoreCase))
            {
                return type;
            }
        }

        return null;
    }

    public static MethodInfo? FindMethod(Type controllerType, string httpMethod, string route)
    {
        foreach (MethodInfo method in controllerType.GetMethods())
        {
            string? methodRoute = null;
            if (httpMethod == "GET" || httpMethod == "HEAD")
            {
                methodRoute = method.GetCustomAttribute<GetAttribute>()?.Route;
            }
            else if (httpMethod == "POST")
            {
                methodRoute = method.GetCustomAttribute<PostAttribute>()?.Route;
            }

            if (methodRoute != null && methodRoute.Equals(route, StringComparison.OrdinalIgnoreCase))
            {
                return method;
            }
        }

        return null;
    }

    public static object?[] BindArguments(MethodInfo method, Dictionary<string, string> values)
    {
        ParameterInfo[] parameters = method.GetParameters();
        object?[] arguments = new object?[parameters.Length];

        for (int i = 0; i < parameters.Length; i++)
        {
            ParameterInfo parameter = parameters[i];
            values.TryGetValue(parameter.Name!, out string? value);

            if (string.IsNullOrWhiteSpace(value) && parameter.HasDefaultValue && parameter.ParameterType != typeof(string))
            {
                arguments[i] = parameter.DefaultValue;
                continue;
            }

            arguments[i] = ConvertValue(value, parameter.ParameterType);
        }

        return arguments;
    }

    public static object? ConvertValue(string? value, Type type)
    {
        if (type == typeof(string))
        {
            return value;
        }

        Type? nullableType = Nullable.GetUnderlyingType(type);
        Type targetType = nullableType ?? type;
        if (string.IsNullOrWhiteSpace(value))
        {
            if (nullableType != null)
            {
                return null;
            }

            if (targetType == typeof(bool))
            {
                return false;
            }

            throw new ArgumentException("Не передано значение");
        }

        value = value.Trim();
        if (targetType == typeof(bool))
        {
            string normalized = value.ToLowerInvariant();
            if (normalized == "true" || normalized == "on" || normalized == "1" || normalized == "yes")
            {
                return true;
            }

            if (normalized == "false" || normalized == "off" || normalized == "0" || normalized == "no")
            {
                return false;
            }

            throw new FormatException("Некорректное логическое значение");
        }

        if (targetType == typeof(decimal) || targetType == typeof(double))
        {
            value = value.Replace(',', '.');
        }

        return Convert.ChangeType(value, targetType, CultureInfo.InvariantCulture);
    }

    private static async Task<Dictionary<string, string>> ReadValuesAsync(HttpListenerRequest request)
    {
        string query = request.Url?.Query.TrimStart('?') ?? "";
        Dictionary<string, string> values = ParseForm(query);

        if (request.HttpMethod != "POST" || !request.HasEntityBody)
        {
            return values;
        }

        if (request.ContentLength64 > MaxBodySize)
        {
            throw new ArgumentException("Слишком большой запрос");
        }

        using var reader = new StreamReader(request.InputStream, System.Text.Encoding.UTF8);
        char[] buffer = new char[MaxBodySize + 1];
        int charsRead = await reader.ReadBlockAsync(buffer, 0, buffer.Length);
        if (charsRead > MaxBodySize)
        {
            throw new ArgumentException("Слишком большой запрос");
        }

        Dictionary<string, string> formValues = ParseForm(new string(buffer, 0, charsRead));
        foreach (KeyValuePair<string, string> field in formValues)
        {
            values[field.Key] = field.Value;
        }

        return values;
    }

    public static Dictionary<string, string> ParseForm(string body)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (string field in body.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] pair = field.Split('=', 2);
            string name = WebUtility.UrlDecode(pair[0]);
            string value = "";
            if (pair.Length == 2)
            {
                value = WebUtility.UrlDecode(pair[1]);
            }

            if (name.Length > 0)
            {
                values[name] = value;
            }
        }

        return values;
    }

    public static async Task<IHttpResult> ToResultAsync(object? returned)
    {
        if (returned is Task<IHttpResult> responseTask)
        {
            returned = await responseTask;
        }
        else if (returned is Task task)
        {
            await task;
            returned = task.GetType().GetProperty("Result")?.GetValue(task);

            if (returned != null && returned.GetType().FullName == "System.Threading.Tasks.VoidTaskResult")
            {
                returned = null;
            }
        }

        if (returned is IHttpResult httpResult)
        {
            return httpResult;
        }

        if (returned is string text)
        {
            return new PageResult(text);
        }

        if (returned == null)
        {
            return new ContentResult("", "text/plain; charset=utf-8", 204);
        }

        return new JsonResult(returned);
    }
}
