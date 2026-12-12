using ServerOris.Framework.Attributes;
using ServerOris.Framework.Controllers;
using ServerOris.Framework.Results;

namespace ServerOris.Controllers;

[HttpController("auth")]
public class AuthController : BaseController
{
    [Get("login")]
    public IHttpResult Login()
    {
        return Page("login.html");
    }

    [Post("login")]
    public IHttpResult Login(string email, string password)
    {
        Console.WriteLine("login: " + email);
        Console.WriteLine("password: " + password);
        return Redirect("/auth/login");
    }
}
