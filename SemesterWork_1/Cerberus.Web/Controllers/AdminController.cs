using Cerberus.Web.Models;
using Cerberus.Web.Repositories;
using Cerberus.Web.Services;
using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Errors;
using MiniHttpServer.Framework.Results;

namespace Cerberus.Web.Controllers;

[HttpController("admin")]
[Authorize(Role = Roles.Admin)]
public class AdminController : SiteController
{
    private readonly RuleService rules;
    private readonly CardService cards;
    private readonly IUserRepository users;
    private readonly IExpansionRepository expansions;

    public AdminController(RuleService rules, CardService cards, IUserRepository users, IExpansionRepository expansions)
    {
        this.rules = rules;
        this.cards = cards;
        this.users = users;
        this.expansions = expansions;
    }

    [Get("index")]
    public async Task<IHttpResult> Index()
    {
        return View("Admin/Index.html", "Админка", new
        {
            RulesCount = (await rules.GetAllAsync()).Count,
            CardsCount = (await cards.SearchAsync(null, null)).Count,
            UsersCount = (await users.GetAllAsync()).Count
        });
    }

    [Get("rules")]
    public async Task<IHttpResult> Rules()
    {
        IReadOnlyList<RuleSection> all = await rules.GetAllAsync();

        var sections = new List<object>();
        foreach (RuleSection section in all)
        {
            sections.Add(new { section.Id, Title = H(section.Title), section.SortOrder });
        }

        return View("Admin/Rules.html", "Админка: правила", new { Sections = sections.ToArray() });
    }

    [Get("rule-edit")]
    public async Task<IHttpResult> RuleEdit(int? id)
    {
        if (id == null)
        {
            return RuleForm(null, "", "", "100", new Dictionary<string, string>(), 200);
        }

        RuleSection section = await rules.GetAsync(id.Value) ?? throw HttpException.NotFound("Раздел не найден");
        return RuleForm(section.Id, section.Title, section.Content, section.SortOrder.ToString(), new Dictionary<string, string>(), 200);
    }

    [Post("rule-save")]
    public async Task<IHttpResult> RuleSave(int? id, string? title, string? content, string? sortOrder)
    {
        ServiceResult result = await rules.SaveAsync(id, title, content, sortOrder);

        if (!result.Success)
        {
            return RuleForm(id, title, HtmlSanitizer.Sanitize(content), sortOrder, result.Errors, 400);
        }

        return Redirect("/admin/rules");
    }

    [Post("rule-delete")]
    public async Task<IHttpResult> RuleDelete(int id)
    {
        if (!await rules.DeleteAsync(id))
        {
            throw HttpException.NotFound("Раздел не найден");
        }
        return Redirect("/admin/rules");
    }

    [Get("cards")]
    public async Task<IHttpResult> Cards()
    {
        IReadOnlyList<CardViewModel> all = await cards.SearchAsync(null, null);

        return View("Admin/Cards.html", "Админка: карты", new
        {
            Cards = CardViewModel.EncodeList(all)
        });
    }

    [Get("card-edit")]
    public async Task<IHttpResult> CardEdit(int? id)
    {
        if (id == null)
        {
            return await CardFormAsync(null, new CardForm { Copies = "1", Kind = "Поддержка" }, new Dictionary<string, string>(), 200);
        }

        Card card = await cards.GetAsync(id.Value) ?? throw HttpException.NotFound("Карта не найдена");
        var form = new CardForm
        {
            Name = card.Name,
            Kind = card.Kind,
            Copies = card.Copies.ToString(),
            SimpleEffect = card.SimpleEffect,
            Cost = card.Cost,
            AdvancedEffect = card.AdvancedEffect,
            ImageUrl = card.ImageUrl,
            Description = card.Description,
            ExpansionId = card.ExpansionId.ToString()
        };

        return await CardFormAsync(card.Id, form, new Dictionary<string, string>(), 200);
    }

    [Post("card-save")]
    public async Task<IHttpResult> CardSave(int? id, string? name, string? kind, string? copies, string? simpleEffect,
        string? cost, string? advancedEffect, string? imageUrl, string? description, string? expansionId)
    {
        var form = new CardForm
        {
            Name = name ?? "",
            Kind = kind ?? "",
            Copies = copies ?? "",
            SimpleEffect = simpleEffect ?? "",
            Cost = cost ?? "",
            AdvancedEffect = advancedEffect ?? "",
            ImageUrl = imageUrl ?? "",
            Description = description ?? "",
            ExpansionId = expansionId ?? ""
        };

        ServiceResult result = await cards.SaveAsync(id, form);

        if (!result.Success)
        {
            return await CardFormAsync(id, form, result.Errors, 400);
        }

        string action = "добавлена";
        if (id.HasValue)
        {
            action = "изменена";
        }
        Console.WriteLine($"Админка: карта {action}, ID {result.Id}");
        return Redirect("/admin/cards");
    }

    [Post("card-delete")]
    public async Task<IHttpResult> CardDelete(int id)
    {
        if (!await cards.DeleteAsync(id))
        {
            throw HttpException.NotFound("Карта не найдена");
        }

        Console.WriteLine($"Админка: карта удалена, ID {id}");
        return Redirect("/admin/cards");
    }

    [Get("users")]
    public async Task<IHttpResult> Users()
    {
        IReadOnlyList<User> all = await users.GetAllAsync();

        var userRows = new List<object>();
        foreach (User user in all)
        {
            userRows.Add(new
            {
                user.Id,
                Login = H(user.Login),
                Email = H(user.Email),
                Role = H(user.Role),
                IsAdmin = user.Role == Roles.Admin,
                Date = Date(user.CreatedAt)
            });
        }

        return View("Admin/Users.html", "Админка: пользователи", new { Users = userRows.ToArray() });
    }

    private IHttpResult RuleForm(int? id, string? title, string? content, string? sortOrder, Dictionary<string, string> errors, int statusCode)
    {
        string safeContent = HtmlSanitizer.Sanitize(content);

        string pageTitle = "Новый раздел";
        if (id.HasValue)
        {
            pageTitle = "Редактирование раздела";
        }

        return View("Admin/RuleEdit.html", pageTitle, new
        {
            IsNew = !id.HasValue,
            Id = id ?? 0,
            Title = H(title),
            ContentHtml = safeContent,
            ContentEncoded = H(safeContent),
            SortOrder = H(sortOrder),
            TitleError = Error(errors, "Title"),
            ContentError = Error(errors, "Content"),
            SortOrderError = Error(errors, "SortOrder"),
            HasErrors = errors.Count > 0
        }, statusCode);
    }

    private async Task<IHttpResult> CardFormAsync(int? id, CardForm form, Dictionary<string, string> errors, int statusCode)
    {
        IReadOnlyList<Expansion> availableExpansions = await expansions.GetAllAsync();
        string safeDescription = HtmlSanitizer.Sanitize(form.Description);

        string pageTitle = "Новая карта";
        if (id.HasValue)
        {
            pageTitle = "Редактирование карты";
        }

        var kindOptions = new List<(string Value, string Label)>();
        foreach (string kind in CardService.Kinds)
        {
            kindOptions.Add((kind, kind));
        }

        var expansionOptions = new List<(string Value, string Label)>();
        foreach (Expansion expansion in availableExpansions)
        {
            expansionOptions.Add((expansion.Id.ToString(), $"{expansion.Name} ({expansion.Year})"));
        }

        return View("Admin/CardEdit.html", pageTitle, new
        {
            IsNew = !id.HasValue,
            Id = id ?? 0,
            Name = H(form.Name),
            Kinds = Options(kindOptions, form.Kind),
            Copies = H(form.Copies),
            SimpleEffect = H(form.SimpleEffect),
            Cost = H(form.Cost),
            AdvancedEffect = H(form.AdvancedEffect),
            ImageUrl = H(form.ImageUrl),
            DescriptionHtml = safeDescription,
            DescriptionEncoded = H(safeDescription),
            Expansions = Options(expansionOptions, form.ExpansionId),
            NameError = Error(errors, "Name"),
            KindError = Error(errors, "Kind"),
            CopiesError = Error(errors, "Copies"),
            SimpleEffectError = Error(errors, "SimpleEffect"),
            CostError = Error(errors, "Cost"),
            AdvancedEffectError = Error(errors, "AdvancedEffect"),
            ImageUrlError = Error(errors, "ImageUrl"),
            ExpansionIdError = Error(errors, "ExpansionId"),
            HasErrors = errors.Count > 0
        }, statusCode);
    }
}
