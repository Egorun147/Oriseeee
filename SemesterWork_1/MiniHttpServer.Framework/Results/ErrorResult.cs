using MiniHttpServer.Framework.Errors;

namespace MiniHttpServer.Framework.Results;

public class ErrorResult : ContentResult
{
    public ErrorResult(int statusCode, string? message = null)
        : base(ErrorPage.Render(statusCode, message), "text/html; charset=utf-8", statusCode)
    {
    }
}
