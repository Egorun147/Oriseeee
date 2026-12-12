using System.Net;
using MiniTemplateEngine;
using ServerOris.Framework.Authentication;
using ServerOris.Framework.Results;

namespace ServerOris.Framework.Controllers;

public abstract class BaseController
{
    private static readonly IHtmlTemplateRenderer renderer = new HtmlTemplateRenderer();

    public const string SessionCookieName = "sessionId";
    // Обработчик передаёт эти объекты перед вызовом действия контроллера.
    protected HttpListenerContext Context { get; private set; } = null!;
    protected IUserSessionService SessionService { get; private set; } = null!;

    public void Initialize(HttpListenerContext context, IUserSessionService sessionService)
    {
        Context = context;
        SessionService = sessionService;
    }


    protected HtmlResult Html(string html)
    {
        return new HtmlResult(html);
    }

    protected HtmlResult Page(string fileName)
    {
        string filePath = Path.Combine(AppContext.BaseDirectory, "static", fileName);
        return new HtmlResult(File.ReadAllText(filePath));
    }

    protected PageResult Page(string templateName, object model)
    {
        string filePath = Path.Combine(AppContext.BaseDirectory, "Templates", templateName);
        return new PageResult(renderer.RenderFromFile(filePath, model));
    }

    protected JsonResult Json(object? data)
    {
        return new JsonResult(data);
    }

    protected RedirectResult Redirect(string location)
    {
        return new RedirectResult(location);
    }
}
