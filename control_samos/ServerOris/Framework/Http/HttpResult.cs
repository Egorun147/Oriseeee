using System.Net;

namespace ServerOris.Framework.Http;

public sealed class HttpResult
{
    public int StatusCode { get; }
    public string Body { get; }
    public string? Location { get; }
    public string ContentType { get; }

    private HttpResult(int statusCode, string body, string? location = null)
    {
        StatusCode = statusCode;
        Body = body;
        Location = location;
        ContentType = "text/html; charset=utf-8";
    }

    public static HttpResult Html(string body, int statusCode = 200)
    {
        ArgumentNullException.ThrowIfNull(body);
        return new HttpResult(statusCode, body);
    }

    public static HttpResult Redirect(string location)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(location);
        return new HttpResult(303, string.Empty, location);
    }

    public static HttpResult NoContent()
    {
        return new HttpResult(204, string.Empty);
    }

    public static HttpResult Error(int statusCode, string message)
    {
        string encodedMessage = WebUtility.HtmlEncode(message);
        string html = $"<!DOCTYPE html><html lang=\"ru\"><head><meta charset=\"utf-8\"><title>Ошибка {statusCode}</title></head>" +
                      $"<body><h1>Ошибка {statusCode}</h1><p>{encodedMessage}</p><a href=\"/inventory\">На склад</a></body></html>";
        return Html(html, statusCode);
    }
}
