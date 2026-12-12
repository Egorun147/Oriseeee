namespace MiniHttpServer.Framework.Errors;

public class HttpException : Exception
{
    public int StatusCode { get; }

    public HttpException(int statusCode, string message) : base(message)
    {
        StatusCode = statusCode;
    }

    public static HttpException NotFound(string message = "Страница не найдена") => new(404, message);
    public static HttpException BadRequest(string message = "Некорректный запрос") => new(400, message);
    public static HttpException Forbidden(string message = "Доступ запрещён") => new(403, message);
}
