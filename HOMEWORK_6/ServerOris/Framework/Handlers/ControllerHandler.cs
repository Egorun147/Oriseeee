using System.Net;
using System.Reflection;
using ServerOris.Framework.Attributes;
using ServerOris.Framework.Controllers;
using ServerOris.Framework.Results;

namespace ServerOris.Framework.Handlers;

class ControllerHandler : Handler
{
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

        var controller = Activator.CreateInstance(controllerType);

        if (controller is BaseController baseController)
        {
            baseController.Context = context;
        }

        object?[] arguments;

        if (context.Request.HttpMethod == "POST")
        {
            arguments = ReadForm(context);
        }
        else
        {
            ParameterInfo[] parameters = controllerMethod.GetParameters();
            arguments = new object?[parameters.Length];

            for (int i = 0; i < parameters.Length; i++)
            {
                arguments[i] = context.Request.QueryString[parameters[i].Name!];
            }
        }

        object? result = controllerMethod.Invoke(controller, arguments);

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

    private object?[] ReadForm(HttpListenerContext context)
    {
        using StreamReader reader = new StreamReader(
            context.Request.InputStream,
            context.Request.ContentEncoding);

        string data = reader.ReadToEnd();

        string login = "";
        string password = "";

        foreach (string field in data.Split('&'))
        {
            string[] pair = field.Split('=', 2);

            if (pair.Length != 2)
            {
                continue;
            }

            string name = WebUtility.UrlDecode(pair[0]);
            string value = WebUtility.UrlDecode(pair[1]);

            if (name == "email")
            {
                login = value;
            }

            if (name == "password")
            {
                password = value;
            }
        }

        return new object?[] { login, password };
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
