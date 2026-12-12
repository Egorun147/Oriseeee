using Cerberus.Web.Models;
using Cerberus.Web.Services;

namespace Cerberus.Web.UnitTests;

[TestClass]
public class ContentServiceTests
{
    private FakeCardRepository cards = null!;
    private FakeExpansionRepository expansions = null!;
    private FakeRuleSectionRepository rules = null!;
    private CardService cardService = null!;
    private RuleService ruleService = null!;

    [TestInitialize]
    public async Task Setup()
    {
        cards = new FakeCardRepository();
        expansions = new FakeExpansionRepository();
        rules = new FakeRuleSectionRepository();
        cardService = new CardService(cards, expansions, new FakeIconProvider());
        ruleService = new RuleService(rules);

        await expansions.AddAsync(new Expansion { Name = "Базовая игра", Year = 2017 });
        await cards.AddAsync(new Card { Name = "Эгоизм", Kind = "Поддержка", Copies = 4, SimpleEffect = "Вперёд на 1", Cost = "Сброс", AdvancedEffect = "Вперёд на 2", ExpansionId = 1 });
        await cards.AddAsync(new Card { Name = "Засада", Kind = "Коварство", Copies = 3, Cost = "Сброс", AdvancedEffect = "Цербер на 2", ExpansionId = 1 });
    }

    private static CardForm ValidCard() => new()
    {
        Name = "Новая", Kind = "Сокровище", Copies = "1", Cost = "Нет", AdvancedEffect = "Вы на 4 вперёд",
        ImageUrl = "/images/cards/heroes/hero1.png", ExpansionId = "1", Description = "<p>ok</p><script>x</script>"
    };

    [TestMethod]
    [DataRow("Поддержка", "Поддержка")]
    [DataRow("коварство", "Коварство")]
    [DataRow("  Сокровище ", "Сокровище")]
    [DataRow("мусор", null)]
    [DataRow("", null)]
    [DataRow(null, null)]
    public void NormalizeKind(string? input, string? expected)
    {
        Assert.AreEqual(expected, CardService.NormalizeKind(input));
    }

    [TestMethod]
    public void NormalizeQuery_TrimsAndLimits()
    {
        Assert.IsNull(CardService.NormalizeQuery("   "));
        Assert.AreEqual("лодка", CardService.NormalizeQuery("  лодка "));
        Assert.HasCount(CardService.MaxQueryLength, CardService.NormalizeQuery(new string('a', 500))!);
    }

    [TestMethod]
    public async Task Search_FiltersByKindAndIgnoresUnknownKind()
    {
        Assert.HasCount(1, await cardService.SearchAsync(null, "Коварство"));
        Assert.HasCount(2, await cardService.SearchAsync(null, "неизвестно"));
        Assert.HasCount(1, await cardService.SearchAsync("эго", null));
    }

    [TestMethod]
    public async Task ToViewModel_UsesIconsOrTextFallback()
    {
        var all = await cardService.SearchAsync(null, null);
        CardViewModel egoism = all.Single(c => c.Name == "Эгоизм");
        CardViewModel ambush = all.Single(c => c.Name == "Засада");

        Assert.AreEqual("me", egoism.Simple[0].Icon);
        Assert.AreEqual("support", egoism.KindClass);
        Assert.AreEqual("cunning", ambush.KindClass);
        Assert.IsFalse(ambush.HasSimple);
        Assert.AreEqual("Цербер на 2", ambush.Advanced[0].Value);
    }

    [TestMethod]
    public async Task ToViewModel_ChangedEffectUsesTextAndKeepsUnchangedIcons()
    {
        Card card = (await cards.GetByIdAsync(1))!;
        card.SimpleEffect = "Новый эффект";

        CardViewModel model = cardService.ToViewModel(card);

        Assert.AreEqual("Новый эффект", model.Simple.Single().Value);
        Assert.IsFalse(model.Simple.Single().HasIcon);
        Assert.AreEqual("card", model.Cost.Single().Icon);
    }

    [TestMethod]
    public void Encoded_EscapesHtml()
    {
        var vm = new CardViewModel { Name = "<b>x</b>", Simple = new() { new IconToken { Value = "<i>" } } };

        CardViewModel encoded = vm.Encoded();

        Assert.AreEqual("&lt;b&gt;x&lt;/b&gt;", encoded.Name);
        Assert.AreEqual("&lt;i&gt;", encoded.Simple[0].Value);
    }

    [TestMethod]
    public async Task SaveCard_Valid_SanitizesDescription()
    {
        ServiceResult result = await cardService.SaveAsync(null, ValidCard());

        Assert.IsTrue(result.Success);
        Card card = (await cards.GetByIdAsync(result.Id))!;
        Assert.AreEqual("<p>ok</p>", card.Description);
    }

    [TestMethod]
    public async Task SaveCard_Invalid_ReturnsFieldErrors()
    {
        CardForm form = ValidCard();
        form.Name = "";
        form.Kind = "Хлам";
        form.Copies = "abc";
        form.ImageUrl = "javascript:alert(1)";
        form.ExpansionId = "99";

        ServiceResult result = await cardService.SaveAsync(null, form);

        Assert.IsFalse(result.Success);
        CollectionAssert.IsSubsetOf(new[] { "Name", "Kind", "Copies", "ImageUrl", "ExpansionId" }, result.Errors.Keys.ToArray());
        Assert.AreEqual(2, cards.Count);
    }

    [TestMethod]
    public async Task SaveCard_UpdateMissing_ReportsError()
    {
        ServiceResult result = await cardService.SaveAsync(404, ValidCard());

        Assert.IsFalse(result.Success);
    }

    [TestMethod]
    public async Task Rule_SaveSanitizesAndOrders()
    {
        await ruleService.SaveAsync(null, "Второй", "<p>b</p>", "20");
        ServiceResult result = await ruleService.SaveAsync(null, "Первый", "<p onclick=\"x()\">a</p><script>bad()</script>", "10");

        Assert.IsTrue(result.Success);
        IReadOnlyList<RuleSection> all = await ruleService.GetAllAsync();
        Assert.AreEqual("Первый", all[0].Title);
        Assert.AreEqual("<p>a</p>", all[0].Content);
    }

    [TestMethod]
    public async Task Rule_Invalid_ReturnsErrors()
    {
        ServiceResult result = await ruleService.SaveAsync(null, " ", "<p><br></p>", "-1");

        CollectionAssert.AreEquivalent(new[] { "Title", "Content", "SortOrder" }, result.Errors.Keys.ToArray());
        Assert.AreEqual(0, rules.Count);
    }
}
