using System.Net;

namespace MiniHttpServer.Framework.Results;

public class RedirectResult : IHttpResult
{
    public string Location { get; }

    public RedirectResult(string location)
    {
        Location = location;
    }

    public Task ExecuteAsync(HttpListenerContext context)
    {
        context.Response.StatusCode = 303;
        context.Response.RedirectLocation = Location;
        context.Response.Close();
        return Task.CompletedTask;
    }
}
