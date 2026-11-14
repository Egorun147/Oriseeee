using System.Net;
using System.Text;

namespace ServerOris.Framework.Results;

public class HtmlResult : IHttpResult
{
    public string Html { get; }
    public int StatusCode { get; }

    public HtmlResult(string html, int statusCode = 200)
    {
        Html = html;
        StatusCode = statusCode;
    }

    public async Task Execute(HttpListenerContext context)
    {
        byte[] buffer = Encoding.UTF8.GetBytes(Html);

        context.Response.StatusCode = StatusCode;
        context.Response.ContentType = "text/html; charset=utf-8";
        context.Response.ContentLength64 = buffer.Length;
        await context.Response.OutputStream.WriteAsync(buffer);
        context.Response.Close();
    }
}
