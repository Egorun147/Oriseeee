using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Results;

namespace Cerberus.Web.Controllers;

[HttpController("home")]
public class HomeController : SiteController
{
    [Get("index")]
    public IHttpResult Index()
    {
        return View("Home/Index.html", "Главная", new { IsAuthenticated });
    }
}
