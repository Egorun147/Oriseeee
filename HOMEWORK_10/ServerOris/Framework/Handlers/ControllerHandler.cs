using System.Globalization;
using System.Net;
using System.Reflection;
using ServerOris.Framework.Attributes;
using ServerOris.Framework.Authentication;
using ServerOris.Framework.Controllers;
using ServerOris.Framework.Results;

namespace ServerOris.Framework.Handlers;

public class ControllerHandler : Handler
{
    private readonly IUserSessionService sessionService;

    public ControllerHandler(IUserSessionService sessionService)
    {
        this.sessionService = sessionService;
    }

    public bool IsAuthorized(Type controllerType, MethodInfo method, string? sessionId)
    {
        bool requiresAuthorization = controllerType.IsDefined(typeof(AuthorizeAttribute), true) ||
                                     method.IsDefined(typeof(AuthorizeAttribute), true);

        if (!requiresAuthorization)
        {
            return true;
        }

        return sessionService.GetUserId(sessionId).HasValue;
    }

    public override async Task HandleRequest(HttpListenerContext context)
    {
        string[] parts = context.Request.Url!.AbsolutePath
            .Split('/', StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length != 2)
        {
            await NotFound(context);
            return;
        }

        string controllerRoute = parts[0];
        string methodRoute = parts[1];
        Type? controllerType = null;

        foreach (Type type in Assembly.GetExecutingAssembly().GetTypes())
        {
            var attribute = type.GetCustomAttribute<HttpControllerAttribute>();

            if (attribute != null && attribute.Route == controllerRoute)
            {
                controllerType = type;
                break;
            }
        }

        if (controllerType == null)
        {
            await NotFound(context);
            return;
        }

        MethodInfo? controllerMethod = null;

        foreach (MethodInfo method in controllerType.GetMethods())
        {
            string? route = null;

            if (context.Request.HttpMethod == "GET")
            {
                route = method.GetCustomAttribute<GetAttribute>()?.Route;
            }
            else if (context.Request.HttpMethod == "POST")
            {
                route = method.GetCustomAttribute<PostAttribute>()?.Route;
            }

            if (route != null && route == methodRoute)
            {
                controllerMethod = method;
                break;
            }
        }

        if (controllerMethod == null)
        {
            await NotFound(context);
            return;
        }

        // Сначала проверяем доступ, затем читаем форму и вызываем действие.
        string? sessionId = context.Request.Cookies[BaseController.SessionCookieName]?.Value;
        if (!IsAuthorized(controllerType, controllerMethod, sessionId))
        {
            context.Response.StatusCode = 401;
            context.Response.Close();
            return;
        }

        var controller = Activator.CreateInstance(controllerType);

        if (controller is BaseController baseController)
        {
            baseController.Initialize(context, sessionService);
        }

        Dictionary<string, string> values = new Dictionary<string, string>();

        foreach (string? key in context.Request.QueryString.AllKeys)
        {
            if (key != null)
            {
                values[key] = context.Request.QueryString[key] ?? "";
            }
        }

        if (context.Request.HttpMethod == "POST")
        {
            foreach (var pair in ReadForm(context))
            {
                values[pair.Key] = pair.Value;
            }
        }

        ParameterInfo[] parameters = controllerMethod.GetParameters();
        object?[] arguments = new object?[parameters.Length];

        try
        {
            for (int i = 0; i < parameters.Length; i++)
            {
                values.TryGetValue(parameters[i].Name!, out string? value);
                arguments[i] = ConvertValue(value, parameters[i].ParameterType);
            }
        }
        catch (FormatException)
        {
            await new HtmlResult("Некорректные данные", 400).Execute(context);
            return;
        }

        object? result = controllerMethod.Invoke(controller, arguments);

        if (result is Task task)
        {
            await task;
            result = task.GetType().GetProperty("Result")?.GetValue(task);
        }

        if (result is IHttpResult httpResult)
        {
            await httpResult.Execute(context);
        }
        else if (result is string html)
        {
            await new HtmlResult(html).Execute(context);
        }
        else
        {
            context.Response.StatusCode = 204;
            context.Response.Close();
        }
    }

    private Dictionary<string, string> ReadForm(HttpListenerContext context)
    {
        using StreamReader reader = new StreamReader(
            context.Request.InputStream,
            context.Request.ContentEncoding);

        string data = reader.ReadToEnd();

        Dictionary<string, string> form = new Dictionary<string, string>();

        foreach (string field in data.Split('&'))
        {
            string[] pair = field.Split('=', 2);

            if (pair.Length != 2)
            {
                continue;
            }

            string name = WebUtility.UrlDecode(pair[0]);
            string value = WebUtility.UrlDecode(pair[1]);

            form[name] = value;
        }

        return form;
    }

    private object? ConvertValue(string? value, Type type)
    {
        if (type == typeof(string))
        {
            return value ?? "";
        }

        Type? nullableType = Nullable.GetUnderlyingType(type);

        if (string.IsNullOrEmpty(value))
        {
            return nullableType != null ? null : Activator.CreateInstance(type);
        }

        return Convert.ChangeType(value, nullableType ?? type, CultureInfo.InvariantCulture);
    }

    private async Task NotFound(HttpListenerContext context)
    {
        if (Succesor != null)
        {
            await Succesor.HandleRequest(context);
            return;
        }

        context.Response.StatusCode = 404;
        context.Response.Close();
    }
}
