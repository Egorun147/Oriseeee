using Cerberus.Web.Models;
using Cerberus.Web.Repositories;
using Cerberus.Web.Services;
using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Errors;
using MiniHttpServer.Framework.Results;

namespace Cerberus.Web.Controllers;

[HttpController("expansions")]
public class ExpansionsController : SiteController
{
    private readonly IExpansionRepository expansions;
    private readonly CardService cards;

    public ExpansionsController(IExpansionRepository expansions, CardService cards)
    {
        this.expansions = expansions;
        this.cards = cards;
    }

    [Get("index")]
    public IHttpResult Index() => Redirect("/expansions/list");

    [Get("list")]
    public async Task<IHttpResult> List()
    {
        IReadOnlyList<Expansion> all = await expansions.GetAllAsync();
        IReadOnlyList<CardViewModel> allCards = await cards.SearchAsync(null, null);

        var items = new List<object>();
        foreach (Expansion expansion in all)
        {
            int cardsCount = 0;
            foreach (CardViewModel card in allCards)
            {
                if (card.ExpansionId == expansion.Id)
                {
                    cardsCount++;
                }
            }

            items.Add(new
            {
                expansion.Id,
                Name = H(expansion.Name),
                expansion.Year,
                Description = H(expansion.Description),
                CardsCount = cardsCount
            });
        }

        return View("Expansions/List.html", "Дополнения", new { Expansions = items.ToArray() });
    }

    [Get("view")]
    public async Task<IHttpResult> ViewExpansion(int id)
    {
        if (id <= 0)
        {
            throw HttpException.NotFound("Дополнение не найдено");
        }

        Expansion? expansion = await expansions.GetByIdAsync(id);
        if (expansion == null)
        {
            throw HttpException.NotFound("Дополнение не найдено");
        }

        IReadOnlyList<CardViewModel> expansionCards = await cards.SearchAsync(null, null, expansion.Id);

        return View("Expansions/View.html", expansion.Name, new
        {
            Name = H(expansion.Name),
            expansion.Year,
            Description = H(expansion.Description),
            HasCards = expansionCards.Count > 0,
            Cards = CardViewModel.EncodeList(expansionCards)
        });
    }
}
