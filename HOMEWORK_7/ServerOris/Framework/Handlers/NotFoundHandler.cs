using System.Net;

namespace ServerOris.Framework.Handlers;

class NotFoundHandler : Handler
{
    public override Task HandleRequest(HttpListenerContext context)
    {
        Console.WriteLine($"Не найдено: {context.Request.HttpMethod} {context.Request.Url!.AbsolutePath}");
        context.Response.StatusCode = 404;
        context.Response.Close();
        return Task.CompletedTask;
    }
}
