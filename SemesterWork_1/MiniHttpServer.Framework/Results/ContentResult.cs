using System.Net;
using System.Text;

namespace MiniHttpServer.Framework.Results;

public class ContentResult : IHttpResult
{
    public string Content { get; }
    public string ContentType { get; }
    public int StatusCode { get; }

    public ContentResult(string content, string contentType, int statusCode = 200)
    {
        Content = content;
        ContentType = contentType;
        StatusCode = statusCode;
    }

    public async Task ExecuteAsync(HttpListenerContext context)
    {
        byte[] buffer = Encoding.UTF8.GetBytes(Content);

        context.Response.StatusCode = StatusCode;
        context.Response.ContentType = ContentType;
        context.Response.ContentLength64 = buffer.Length;

        if (context.Request.HttpMethod != "HEAD")
        {
            await context.Response.OutputStream.WriteAsync(buffer);
        }

        context.Response.Close();
    }
}
