using System.Net;
using MiniHttpServer.Framework.Authentication;
using MiniHttpServer.Framework.Results;
using MiniHttpServer.HtmlTemplating;

namespace MiniHttpServer.Framework.Controllers;

public abstract class BaseController
{
    public const string SessionCookieName = "sessionId";

    private static readonly IHtmlTemplateRenderer renderer = new HtmlTemplateRenderer();

    public static string TemplatesFolder { get; set; } = Path.Combine(AppContext.BaseDirectory, "Templates");

    public HttpListenerContext? Context { get; set; }
    public UserSession? CurrentUser { get; set; }
    public ISessionService? Sessions { get; set; }
    public string? SessionId { get; set; }

    protected bool IsAuthenticated => CurrentUser != null;
    protected bool IsAdmin => CurrentUser?.IsInRole("admin") == true;

    protected IHttpResult Page(string templateName, object model)
    {
        return new PageResult(renderer.RenderFromFile(Path.Combine(TemplatesFolder, templateName), model));
    }

    protected IHttpResult View(string templateName, string title, object model, int statusCode = 200)
    {
        string body = renderer.RenderFromFile(Path.Combine(TemplatesFolder, templateName), model);
        string layoutPath = Path.Combine(TemplatesFolder, "Layout.html");

        if (!File.Exists(layoutPath))
        {
            return new PageResult(body, statusCode);
        }

        string html = renderer.RenderFromFile(layoutPath, new
        {
            Title = WebUtility.HtmlEncode(title),
            Body = body,
            Section = WebUtility.HtmlEncode((Path.GetDirectoryName(templateName) ?? "").ToLowerInvariant()),
            IsAuthenticated,
            IsAdmin,
            UserLogin = WebUtility.HtmlEncode(CurrentUser?.Login ?? ""),
            Year = DateTime.Now.Year
        });

        return new PageResult(html, statusCode);
    }

    protected IHttpResult Json(object? data, int statusCode = 200)
    {
        return new JsonResult(data, statusCode);
    }

    protected IHttpResult Redirect(string location)
    {
        return new RedirectResult(location);
    }

    protected IHttpResult Error(int statusCode, string? message = null)
    {
        return new ErrorResult(statusCode, message);
    }

    protected void SignIn(int userId, string login, string role)
    {
        if (Sessions == null)
        {
            return;
        }

        Sessions.RemoveSession(SessionId);
        SessionId = Sessions.CreateSession(userId, login, role);
        CurrentUser = Sessions.GetSession(SessionId);
        Context?.Response.AppendHeader("Set-Cookie", $"{SessionCookieName}={SessionId}; Path=/; HttpOnly; SameSite=Lax; Max-Age=7200");
    }

    protected void SignOut()
    {
        Sessions?.RemoveSession(SessionId);
        SessionId = null;
        CurrentUser = null;
        Context?.Response.AppendHeader("Set-Cookie", $"{SessionCookieName}=; Path=/; HttpOnly; SameSite=Lax; Max-Age=0");
    }
}
