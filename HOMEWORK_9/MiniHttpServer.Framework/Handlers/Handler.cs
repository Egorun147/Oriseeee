using System.Net;

namespace ServerOris.Framework.Handlers;

abstract class Handler
{
    public Handler? Succesor { get; set; }
    public abstract Task HandleRequest(HttpListenerContext context);

    protected Task ForwardAsync(HttpListenerContext context)
    {
        if (Succesor != null)
        {
            return Succesor.HandleRequest(context);
        }

        context.Response.StatusCode = 404;
        context.Response.Close();
        return Task.CompletedTask;
    }
}