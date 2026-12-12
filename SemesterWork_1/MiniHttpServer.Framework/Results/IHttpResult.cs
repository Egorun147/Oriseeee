using System.Net;

namespace MiniHttpServer.Framework.Results;

public interface IHttpResult
{
    Task ExecuteAsync(HttpListenerContext context);
}
