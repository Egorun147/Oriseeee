using System.Net;

namespace ServerOris.Framework.Results;

public class RedirectResult : IHttpResult
{
    public string Location { get; }

    public RedirectResult(string location)
    {
        Location = location;
    }

    public Task Execute(HttpListenerContext context)
    {
        context.Response.StatusCode = 303;
        context.Response.RedirectLocation = Location;
        context.Response.Close();
        return Task.CompletedTask;
    }
}
