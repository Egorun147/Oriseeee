using System.Net;
using ServerOris.Framework.Results;

namespace ServerOris.Framework.Controllers;

public abstract class BaseController
{
    public HttpListenerContext? Context { get; set; }

    protected HtmlResult Html(string html)
    {
        return new HtmlResult(html);
    }

    protected HtmlResult Page(string fileName)
    {
        string filePath = Path.Combine(AppContext.BaseDirectory, "static", fileName);
        return new HtmlResult(File.ReadAllText(filePath));
    }

    protected JsonResult Json(object data)
    {
        return new JsonResult(data);
    }

    protected RedirectResult Redirect(string location)
    {
        return new RedirectResult(location);
    }
}
