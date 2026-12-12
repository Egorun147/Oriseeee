using System.Net;

namespace ServerOris.Framework.Results;

public interface IHttpResult
{
    Task Execute(HttpListenerContext context);
}
