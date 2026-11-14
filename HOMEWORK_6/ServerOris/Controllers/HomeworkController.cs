using ServerOris.Framework.Attributes;
using ServerOris.Framework.Controllers;
using ServerOris.Framework.Results;
using ServerOris.Services;

namespace ServerOris.Controllers;

[HttpController("home-work")]
public class HomeworkController : BaseController
{
    private readonly IEmailService emailService;

    public HomeworkController() : this(new EmailService())
    {
    }

    public HomeworkController(IEmailService emailService)
    {
        this.emailService = emailService;
    }

    [Get("send")]
    public IHttpResult Send(string? to)
    {
        if (!emailService.IsValidAddress(to))
        {
            return Html("Укажи корректную почту через ?to=адрес");
        }

        return Html(emailService.SendHomework(to!));
    }

    [Get("info")]
    public IHttpResult Info()
    {
        return Json(new
        {
            fullName = "Свечников Егор Алексеевич",
            group = "11-541"
        });
    }
}
