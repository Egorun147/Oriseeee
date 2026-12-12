using Cerberus.Web.Models;
using Cerberus.Web.Services;
using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Errors;
using MiniHttpServer.Framework.Results;

namespace Cerberus.Web.Controllers;

[HttpController("rules")]
public class RulesController : SiteController
{
    private readonly RuleService rules;

    public RulesController(RuleService rules)
    {
        this.rules = rules;
    }

    [Get("index")]
    public IHttpResult Index() => Redirect("/rules/list");

    [Get("list")]
    public async Task<IHttpResult> List()
    {
        IReadOnlyList<RuleSection> sections = await rules.GetAllAsync();

        var items = new List<object>();
        foreach (RuleSection section in sections)
        {
            items.Add(new
            {
                section.Id,
                Title = H(section.Title),
                Content = HtmlSanitizer.Sanitize(section.Content)
            });
        }

        return View("Rules/List.html", "Правила игры", new
        {
            HasSections = items.Count > 0,
            Sections = items.ToArray()
        });
    }

    [Get("view")]
    public async Task<IHttpResult> ViewSection(int id)
    {
        RuleSection section = await rules.GetAsync(id) ?? throw HttpException.NotFound("Раздел правил не найден");
        return Redirect($"/rules/list#rule-{section.Id}");
    }
}
