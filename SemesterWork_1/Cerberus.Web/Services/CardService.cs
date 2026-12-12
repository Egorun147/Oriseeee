using System.Globalization;
using System.Net;
using Cerberus.Web.Models;
using Cerberus.Web.Repositories;
using MiniHttpServer.ORM.Validation;

namespace Cerberus.Web.Services;

public class CardViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Kind { get; set; } = "";
    public string KindClass { get; set; } = "";
    public int Copies { get; set; }
    public string Expansion { get; set; } = "";
    public int ExpansionId { get; set; }
    public string ImageUrl { get; set; } = "";
    public bool HasImage { get; set; }
    public bool HasSimple { get; set; }
    public List<IconToken> Simple { get; set; } = new();
    public List<IconToken> Cost { get; set; } = new();
    public List<IconToken> Advanced { get; set; } = new();
    public string SimpleText { get; set; } = "";
    public string CostText { get; set; } = "";
    public string AdvancedText { get; set; } = "";

    public CardViewModel Encoded()
    {
        return new CardViewModel
        {
            Id = Id,
            Name = WebUtility.HtmlEncode(Name),
            Kind = WebUtility.HtmlEncode(Kind),
            KindClass = WebUtility.HtmlEncode(KindClass),
            Copies = Copies,
            Expansion = WebUtility.HtmlEncode(Expansion),
            ExpansionId = ExpansionId,
            ImageUrl = WebUtility.HtmlEncode(ImageUrl),
            HasImage = HasImage,
            HasSimple = HasSimple,
            Simple = EncodeTokens(Simple),
            Cost = EncodeTokens(Cost),
            Advanced = EncodeTokens(Advanced),
            SimpleText = WebUtility.HtmlEncode(SimpleText),
            CostText = WebUtility.HtmlEncode(CostText),
            AdvancedText = WebUtility.HtmlEncode(AdvancedText)
        };
    }

    public static CardViewModel[] EncodeList(IReadOnlyList<CardViewModel> cards)
    {
        var encodedCards = new CardViewModel[cards.Count];
        for (int index = 0; index < cards.Count; index++)
        {
            encodedCards[index] = cards[index].Encoded();
        }

        return encodedCards;
    }

    private static List<IconToken> EncodeTokens(List<IconToken> tokens)
    {
        var encoded = new List<IconToken>();
        foreach (IconToken token in tokens)
        {
            encoded.Add(new IconToken
            {
                Icon = WebUtility.HtmlEncode(token.Icon),
                Icon2 = WebUtility.HtmlEncode(token.Icon2),
                Drop2 = token.Drop2,
                All = token.All,
                ValueClass = WebUtility.HtmlEncode(token.ValueClass),
                Value = WebUtility.HtmlEncode(token.Value),
                HasIcon = token.HasIcon,
                HasIcon2 = token.HasIcon2
            });
        }

        return encoded;
    }
}

public class CardForm
{
    public string Name { get; set; } = "";
    public string Kind { get; set; } = "";
    public string Copies { get; set; } = "";
    public string SimpleEffect { get; set; } = "";
    public string Cost { get; set; } = "";
    public string AdvancedEffect { get; set; } = "";
    public string ImageUrl { get; set; } = "";
    public string Description { get; set; } = "";
    public string ExpansionId { get; set; } = "";
}

public class ServiceResult
{
    public Dictionary<string, string> Errors { get; } = new();
    public bool Success => Errors.Count == 0;
    public int Id { get; set; }

    public ServiceResult AddError(string field, string message)
    {
        Errors.TryAdd(field, message);
        return this;
    }
}

public class CardService
{
    public static readonly IReadOnlyList<string> Kinds = new[] { "Поддержка", "Коварство", "Сокровище" };
    public const int MaxQueryLength = 100;

    private readonly ICardRepository cards;
    private readonly IExpansionRepository expansions;
    private readonly ICardIconProvider icons;

    public CardService(ICardRepository cards, IExpansionRepository expansions, ICardIconProvider icons)
    {
        this.cards = cards;
        this.expansions = expansions;
        this.icons = icons;
    }

    public static string? NormalizeKind(string? kind)
    {
        if (string.IsNullOrWhiteSpace(kind))
        {
            return null;
        }

        string trimmedKind = kind.Trim();
        foreach (string availableKind in Kinds)
        {
            if (availableKind.Equals(trimmedKind, StringComparison.OrdinalIgnoreCase))
            {
                return availableKind;
            }
        }

        return null;
    }

    public static string? NormalizeQuery(string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return null;
        }

        string trimmed = query.Trim();
        if (trimmed.Length > MaxQueryLength)
        {
            return trimmed.Substring(0, MaxQueryLength);
        }

        return trimmed;
    }

    public static string KindClass(string kind)
    {
        if (kind == "Коварство")
        {
            return "cunning";
        }

        if (kind == "Сокровище")
        {
            return "treasure";
        }

        return "support";
    }

    public async Task<IReadOnlyList<CardViewModel>> SearchAsync(string? query, string? kind, int? expansionId = null)
    {
        string? text = NormalizeQuery(query);
        string? cardKind = NormalizeKind(kind);
        IReadOnlyList<Card> foundCards = await cards.SearchAsync(text, cardKind, expansionId);

        var viewModels = new List<CardViewModel>();
        foreach (Card card in foundCards)
        {
            viewModels.Add(ToViewModel(card));
        }

        return viewModels;
    }

    public async Task<Card?> GetAsync(int id)
    {
        if (id <= 0)
        {
            return null;
        }

        return await cards.GetWithExpansionAsync(id);
    }

    public CardViewModel ToViewModel(Card card)
    {
        CardIcons? cardIcons = icons.Find(card.Name);
        string expansionName = card.Expansion?.Name ?? "";

        List<IconToken> simpleTokens = SelectTokens(card.SimpleEffect, cardIcons?.SimpleText, cardIcons?.Simple);
        List<IconToken> costTokens = SelectTokens(card.Cost, cardIcons?.CostText, cardIcons?.Cost);
        List<IconToken> advancedTokens = SelectTokens(card.AdvancedEffect, cardIcons?.AdvancedText, cardIcons?.Advanced);

        return new CardViewModel
        {
            Id = card.Id,
            Name = card.Name,
            Kind = card.Kind,
            KindClass = KindClass(card.Kind),
            Copies = card.Copies,
            Expansion = expansionName,
            ExpansionId = card.ExpansionId,
            ImageUrl = card.ImageUrl,
            HasImage = !string.IsNullOrWhiteSpace(card.ImageUrl),
            HasSimple = !string.IsNullOrWhiteSpace(card.SimpleEffect),
            Simple = simpleTokens,
            Cost = costTokens,
            Advanced = advancedTokens,
            SimpleText = card.SimpleEffect,
            CostText = card.Cost,
            AdvancedText = card.AdvancedEffect
        };
    }

    private static List<IconToken> SelectTokens(string text, string? originalText, List<IconToken>? icons)
    {
        if (icons != null && originalText == text)
        {
            return icons;
        }

        var tokens = new List<IconToken>();
        if (string.IsNullOrWhiteSpace(text))
        {
            return tokens;
        }

        if (text.Length > 40)
        {
            text = text.Substring(0, 40) + "…";
        }

        tokens.Add(new IconToken { ValueClass = "num", Value = text });
        return tokens;
    }

    private async Task ValidateEntityAsync(Card card, ServiceResult result)
    {
        if (card.ExpansionId > 0 && !result.Errors.ContainsKey("ExpansionId"))
        {
            Expansion? expansion = await expansions.GetByIdAsync(card.ExpansionId);
            if (expansion == null)
            {
                result.AddError("ExpansionId", "Такого дополнения нет");
            }
        }

        foreach (ValidationError error in EntityValidator.Validate(card))
        {
            result.AddError(error.Property, error.Message);
        }
    }

    public async Task<ServiceResult> SaveAsync(int? id, CardForm form)
    {
        var result = new ServiceResult();
        Card card = ToEntity(form, result);
        await ValidateEntityAsync(card, result);

        if (!result.Success)
        {
            return result;
        }

        if (!id.HasValue)
        {
            result.Id = await cards.AddAsync(card);
            return result;
        }

        bool saved = await cards.UpdateAsync(id.Value, card);
        if (!saved)
        {
            return result.AddError("Name", "Карта не найдена — возможно, её уже удалили");
        }

        result.Id = id.Value;
        return result;
    }

    public Task<bool> DeleteAsync(int id) => cards.DeleteAsync(id);

    public static Card ToEntity(CardForm form, ServiceResult result)
    {
        string kind = NormalizeKind(form.Kind) ?? TrimField(form.Kind);
        var card = new Card
        {
            Name = TrimField(form.Name),
            Kind = kind,
            SimpleEffect = TrimField(form.SimpleEffect),
            Cost = TrimField(form.Cost),
            AdvancedEffect = TrimField(form.AdvancedEffect),
            ImageUrl = TrimField(form.ImageUrl),
            Description = HtmlSanitizer.Sanitize(form.Description)
        };

        if (int.TryParse(form.Copies, NumberStyles.Integer, CultureInfo.InvariantCulture, out int copies) && copies >= 0 && copies <= 20)
        {
            card.Copies = copies;
        }
        else
        {
            result.AddError("Copies", "Количество копий — целое число от 0 до 20");
        }

        if (int.TryParse(form.ExpansionId, NumberStyles.Integer, CultureInfo.InvariantCulture, out int expansionId) && expansionId > 0)
        {
            card.ExpansionId = expansionId;
        }
        else
        {
            result.AddError("ExpansionId", "Выберите дополнение");
        }

        return card;
    }

    private static string TrimField(string? value)
    {
        return (value ?? "").Trim();
    }
}
