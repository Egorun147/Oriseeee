using Cerberus.Web.Models;
using Cerberus.Web.Services;
using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Errors;
using MiniHttpServer.Framework.Results;

namespace Cerberus.Web.Controllers;

[HttpController("cards")]
public class CardsController : SiteController
{
    private const string WorkshopSource = "https://steamcommunity.com/sharedfiles/filedetails/?id=3542587985";
    private readonly CardService cards;
    private readonly IHeroActionProvider heroActions;

    public CardsController(CardService cards, IHeroActionProvider heroActions)
    {
        this.cards = cards;
        this.heroActions = heroActions;
    }

    [Get("actions")]
    public IHttpResult Actions()
    {
        IReadOnlyList<HeroActions> heroes = heroActions.GetAll();
        var groups = new List<object>();
        HeroActions? completeSet = null;
        bool hasActionPhotos = false;

        foreach (HeroActions hero in heroes)
        {
            groups.Add(BuildActionGroup(hero.Name, hero.Color, hero.Cards, hero.Photos, false));
            if (hero.Photos.Count > 0)
            {
                hasActionPhotos = true;
            }

            if (completeSet == null && hero.Photos.Count == 4)
            {
                completeSet = hero;
            }
        }
        
        if (completeSet != null)
        {
            groups.Insert(0, BuildActionGroup("Цербер", "#a26644", Array.Empty<string>(), completeSet.Photos, true));
        }

        return View("Cards/Actions.html", "Карты действий", new
        {
            HasHeroes = groups.Count > 0,
            HasActionPhotos = hasActionPhotos,
            ActionImageSource = WorkshopSource,
            ActionDetails = HeroActionEffects.All,
            Heroes = groups.ToArray()
        });
    }

    private static object BuildActionGroup(string name, string color, IReadOnlyList<string> cards,
        IReadOnlyList<HeroActionPhoto> photos, bool showBack)
    {
        var images = new List<object>();
        for (int index = 0; index < photos.Count; index++)
        {
            string path = photos[index].Front;
            if (showBack)
            {
                path = photos[index].Back;
            }

            string detailsId = HeroActionEffects.GetId(path);
            images.Add(new
            {
                Image = H(path),
                Number = index + 1,
                HasDetails = detailsId.Length > 0,
                DetailsId = detailsId
            });
        }

        return new
        {
            Name = H(name),
            Color = color,
            Cards = cards,
            HasPhotos = images.Count > 0,
            Photos = images.ToArray()
        };
    }

    [Get("index")]
    public IHttpResult Index()
    {
        return Redirect("/cards/list");
    }

    [Get("list")]
    public async Task<IHttpResult> List(string? q, string? kind)
    {
        string? normalizedKind = CardService.NormalizeKind(kind);
        string query = CardService.NormalizeQuery(q) ?? "";
        IReadOnlyList<CardViewModel> found = await cards.SearchAsync(query, normalizedKind);

        var kinds = new List<(string Value, string Label)> { ("", "Все типы") };
        foreach (string cardKind in CardService.Kinds)
        {
            kinds.Add((cardKind, cardKind));
        }

        return View("Cards/List.html", "Карты", new
        {
            Query = H(query),
            Kinds = Options(kinds, normalizedKind ?? ""),
            Count = found.Count,
            HasCards = found.Count > 0,
            Cards = CardViewModel.EncodeList(found)
        });
    }

    [Get("search")]
    public async Task<IHttpResult> Search(string? q, string? kind)
    {
        IReadOnlyList<CardViewModel> found = await cards.SearchAsync(q, kind);
        return Json(new { Count = found.Count, Cards = found });
    }

    [Get("view")]
    public async Task<IHttpResult> ViewCard(int id)
    {
        Card card = await cards.GetAsync(id) ?? throw HttpException.NotFound("Карта не найдена");
        string description = HtmlSanitizer.Sanitize(card.Description);
        string imageSource = FindImageSource(card.ImageUrl);
        string sourceLabel = "Из официальных правил";
        if (imageSource == WorkshopSource)
        {
            sourceLabel = "Из мода Tabletop Simulator";
        }

        return View("Cards/View.html", card.Name, new
        {
            Card = cards.ToViewModel(card).Encoded(),
            HasImageSource = imageSource.Length > 0,
            ImageSource = H(imageSource),
            ImageSourceLabel = sourceLabel,
            HasDescription = description.Length > 0,
            Description = description
        });
    }

    private static string FindImageSource(string? imageUrl)
    {
        if (imageUrl == null)
        {
            return "";
        }

        if (imageUrl.StartsWith("/images/cards/tts/catalog/", StringComparison.Ordinal))
        {
            return WorkshopSource;
        }

        if (imageUrl.StartsWith("/images/cards/rulebook/base/", StringComparison.Ordinal))
        {
            return "https://hobbygames.ru/download/rules/Cerber_Rules.pdf#page=8";
        }

        if (imageUrl.StartsWith("/images/cards/rulebook/expansion-2/", StringComparison.Ordinal))
        {
            return "https://hobbygames.ru/download/rules/Cerber_Sokrovishcha_Preispodnej_Rules.pdf#page=2";
        }

        if (imageUrl.StartsWith("/images/cards/rulebook/expansion-3/", StringComparison.Ordinal))
        {
            return "https://hobbygames.ru/download/rules/Cerber_Sokrovishcha_Preispodnej_Rules.pdf#page=3";
        }

        return "";
    }
}
