using System.Net;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace ServerOris.Framework.Results;

public class JsonResult : IHttpResult
{
    public object? Data { get; }
    public int StatusCode { get; }

    public JsonResult(object? data, int statusCode = 200)
    {
        Data = data;
        StatusCode = statusCode;
    }

    public string ToJson()
    {
        var options = new JsonSerializerOptions
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        return JsonSerializer.Serialize(Data, options);
    }

    public async Task Execute(HttpListenerContext context)
    {
        byte[] buffer = Encoding.UTF8.GetBytes(ToJson());

        context.Response.StatusCode = StatusCode;
        context.Response.ContentType = "application/json; charset=utf-8";
        context.Response.ContentLength64 = buffer.Length;
        await context.Response.OutputStream.WriteAsync(buffer);
        context.Response.Close();
    }
}
