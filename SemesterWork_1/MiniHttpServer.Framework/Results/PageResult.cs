namespace MiniHttpServer.Framework.Results;

public class PageResult : ContentResult
{
    public PageResult(string html, int statusCode = 200) : base(html, "text/html; charset=utf-8", statusCode)
    {
    }
}
