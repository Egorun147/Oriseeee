using System.Net;

namespace MiniHttpServer.Framework.Handlers;

public abstract class Handler
{
    public Handler? Successor { get; set; }

    public abstract Task HandleRequest(HttpListenerContext context);
}
