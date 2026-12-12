using System.Globalization;
using ServerOris.Framework.Attributes;
using ServerOris.Framework.Controllers;
using ServerOris.Framework.Results;
using ServerOris.Services.Authentication;

namespace ServerOris.Controllers;

[HttpController("auth")]
public class AuthController : BaseController
{
    private const int DemoUserId = 1;
    private const string DemoLogin = "student";
    // Хэш учебного пароля взят из начальных данных семестровой работы.
    private const string DemoPasswordHash = "PBKDF2$100000$7E9dXtZu7gFgYfEKl9EowQ==$JU97hwRCdIiesY6tKyd6KoUjyt0/OkE7xkccXXpQ22M=";
    private readonly Pbkdf2PasswordHasher passwordHasher = new Pbkdf2PasswordHasher();

    [Get("login")]
    public IHttpResult Login()
    {
        return Page("login.html");
    }

    [Post("login")]
    public IHttpResult Login(string email, string password)
    {
        if (email != DemoLogin || !passwordHasher.Verify(password, DemoPasswordHash))
        {
            return new JsonResult(new { Success = false, Message = "Неверный логин или пароль" }, 401);
        }

        // После повторного входа предыдущий идентификатор больше не действует.
        string? oldSessionId = Context.Request.Cookies[SessionCookieName]?.Value;
        SessionService.RemoveSession(oldSessionId);

        string sessionId = SessionService.CreateSession(DemoUserId);
        SetSessionCookie(sessionId, DateTime.UtcNow.AddMinutes(UserSessionService.DefaultLifetimeMinutes));
        return Json(new { Success = true, Message = "Вход выполнен" });
    }

    [Post("logout")]
    public IHttpResult Logout()
    {
        string? sessionId = Context.Request.Cookies[SessionCookieName]?.Value;
        SessionService.RemoveSession(sessionId);

        // Прошедшая дата говорит браузеру удалить cookie.
        SetSessionCookie("", DateTime.UtcNow.AddDays(-1));
        return Json(new { Success = true, Message = "Выход выполнен" });
    }

    private void SetSessionCookie(string value, DateTime expires)
    {
        // Как в семестровой: браузер ограничивает отправку сессионной cookie с чужих сайтов.
        string date = expires.ToString("R", CultureInfo.InvariantCulture);
        string header = $"{SessionCookieName}={value}; Path=/; HttpOnly; SameSite=Lax; Expires={date}";
        if (Context.Request.IsSecureConnection)
        {
            header += "; Secure";
        }

        Context.Response.AppendHeader("Set-Cookie", header);
    }
}
