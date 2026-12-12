using System.Net;
using System.Reflection;
using ServerOris.Framework.Controllers;
using ServerOris.Framework.Results;

namespace ServerOris.Framework.Handlers;

class ControllerHandler(Assembly controllerAssembly) : Handler
{
    public override async Task HandleRequest(HttpListenerContext context)
    {
        string[] parts = context.Request.Url!.AbsolutePath
            .Split('/', StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length != 2)
        {
            await ForwardAsync(context);
            return;
        }

        Type? controllerType = RouteResolver.FindController(controllerAssembly, parts[0]);
        MethodInfo? controllerMethod = null;
        if (controllerType != null)
        {
            controllerMethod = RouteResolver.FindMethod(controllerType, parts[1], context.Request.HttpMethod);
        }
        if (controllerMethod == null)
        {
            await ForwardAsync(context);
            return;
        }

        var controller = Activator.CreateInstance(controllerType!);

        if (controller is BaseController baseController)
        {
            baseController.Context = context;
        }

        string? body = null;
        if (context.Request.HttpMethod == "POST")
        {
            using var reader = new StreamReader(context.Request.InputStream, context.Request.ContentEncoding);
            body = await reader.ReadToEndAsync();
        }

        object?[] arguments;
        try
        {
            var values = RequestParameters.Parse(context.Request.QueryString, body);
            arguments = RequestParameters.BuildArguments(controllerMethod, values);
        }
        catch (Exception ex) when (ex is FormatException or OverflowException or InvalidCastException)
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
}
