using System.Text.Encodings.Web;
using System.Text.Json;

namespace MiniHttpServer.Framework.Results;

public class JsonResult : ContentResult
{
    private static readonly JsonSerializerOptions options = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public JsonResult(object? data, int statusCode = 200)
        : base(JsonSerializer.Serialize(data, options), "application/json; charset=utf-8", statusCode)
    {
    }
}
