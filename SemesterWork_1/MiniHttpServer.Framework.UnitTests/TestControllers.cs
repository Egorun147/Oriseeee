using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Controllers;
using MiniHttpServer.Framework.Errors;
using MiniHttpServer.Framework.Results;

namespace MiniHttpServer.Framework.UnitTests;

public interface IGreeter
{
    string Greet(string name);
}

public class Greeter : IGreeter
{
    public string Greet(string name) => "Привет, " + name;
}

[HttpController("test")]
public class TestController : BaseController
{
    [Get("hello")]
    public string Hello(string? name) => "Привет, " + name;

    [Get("sum")]
    public int Sum(int a, int b) => a + b;

    [Post("save")]
    public IHttpResult Save(int id, string? name, decimal price) => Redirect("/test/list");

    [Get("data")]
    public async Task<IHttpResult> Data()
    {
        await Task.Yield();
        return Json(new { Id = 1, Name = "Иван" });
    }

    [Get("crash")]
    public IHttpResult Crash() => throw new InvalidOperationException("секрет");

    [Get("crash-async")]
    public async Task<IHttpResult> CrashAsync()
    {
        await Task.Yield();
        throw new InvalidOperationException("секрет");
    }

    [Get("missing")]
    public IHttpResult Missing() => throw HttpException.NotFound("Нет такой записи");

    [Get("bad-template")]
    public IHttpResult BadTemplate() => Page("does-not-exist.html", new { });

    [Get("index")]
    public string Index() => "index";

    public IHttpResult GetJson(object data) => Json(data);
}

[HttpController("home")]
public class TestHomeController : BaseController
{
    [Get("index")]
    public string Index() => "главная";
}

[HttpController("di")]
public class DiController : BaseController
{
    private readonly IGreeter greeter;

    public DiController(IGreeter greeter)
    {
        this.greeter = greeter;
    }

    [Get("greet")]
    public string Greet(string? name) => greeter.Greet(name ?? "гость");
}

[HttpController("secure")]
[Authorize]
public class SecureController : BaseController
{
    [Get("profile")]
    public string Profile() => "Профиль " + CurrentUser!.Login;

    [Post("save")]
    public IHttpResult Save() => Redirect("/secure/profile");

    [Get("admin")]
    [Authorize(Role = "admin")]
    public string AdminOnly() => "только админ";
}

[HttpController("panel")]
[Authorize(Role = "admin")]
public class PanelController : BaseController
{
    [Get("index")]
    public string Index() => "панель";
}
