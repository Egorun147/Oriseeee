using Cerberus.Web.Models;
using Cerberus.Web.Services;
using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Results;

namespace Cerberus.Web.Controllers;

[HttpController("auth")]
public class AuthController : SiteController
{
    private readonly AuthService auth;

    public AuthController(AuthService auth)
    {
        this.auth = auth;
    }

    [Get("login")]
    public IHttpResult Login(string? returnUrl)
    {
        if (IsAuthenticated)
        {
            return Redirect(SafeReturnUrl(returnUrl));
        }

        return LoginPage("", returnUrl, "", 200);
    }

    [Post("login")]
    public async Task<IHttpResult> Login(string? login, string? password, string? returnUrl)
    {
        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrEmpty(password))
        {
            return LoginPage(login, returnUrl, "Введите логин и пароль", 400);
        }

        User? user = await auth.LoginAsync(login, password);

        if (user == null)
        {
            return LoginPage(login, returnUrl, "Неверный логин или пароль", 401);
        }

        SignIn(user.Id, user.Login, user.Role);
        return Redirect(SafeReturnUrl(returnUrl));
    }

    [Get("register")]
    public IHttpResult Register()
    {
        if (IsAuthenticated)
        {
            return Redirect("/");
        }

        return RegisterPage(new RegistrationForm(), new Dictionary<string, string>(), 200);
    }

    [Post("register")]
    public async Task<IHttpResult> Register(string? login, string? email, string? password, string? confirmPassword)
    {
        var form = new RegistrationForm
        {
            Login = login ?? "",
            Email = email ?? "",
            Password = password ?? "",
            ConfirmPassword = confirmPassword ?? ""
        };

        ServiceResult result = await auth.RegisterAsync(form);

        if (!result.Success)
        {
            return RegisterPage(form, result.Errors, 400);
        }

        SignIn(result.Id, form.Login.Trim(), Roles.User);
        return Redirect("/");
    }

    [Get("logout")]
    public IHttpResult LogoutGet()
    {
        SignOut();
        return Redirect("/");
    }

    [Post("logout")]
    public IHttpResult Logout()
    {
        SignOut();
        return Redirect("/");
    }

    private IHttpResult LoginPage(string? login, string? returnUrl, string error, int statusCode)
    {
        return View("Auth/Login.html", "Вход", new
        {
            Login = H(login),
            ReturnUrl = H(SafeReturnUrl(returnUrl)),
            Error = H(error),
            HasError = error.Length > 0,
            LoginPattern = H(ValidationPatterns.Login)
        }, statusCode);
    }

    private IHttpResult RegisterPage(RegistrationForm form, Dictionary<string, string> errors, int statusCode)
    {
        return View("Auth/Register.html", "Регистрация", new
        {
            Login = H(form.Login),
            Email = H(form.Email),
            LoginError = Error(errors, "Login"),
            EmailError = Error(errors, "Email"),
            PasswordError = Error(errors, "Password"),
            ConfirmPasswordError = Error(errors, "ConfirmPassword"),
            HasErrors = errors.Count > 0,
            LoginPattern = H(ValidationPatterns.Login),
            EmailPattern = H(ValidationPatterns.Email),
            PasswordPattern = H(ValidationPatterns.Password)
        }, statusCode);
    }
}
