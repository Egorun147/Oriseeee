using System.Globalization;
using MiniHttpServer.HtmlTemplating;

namespace MiniHttpServer.HtmlTemplating.UnitTests;

[TestClass]
public sealed class HtmlTemplateRendererTests
{
    [TestMethod]
    [DataRow("", "")]
    [DataRow("<p>Без переменных</p>", "<p>Без переменных</p>")]
    public void RenderFromString_PlainTemplate_PreservesText(string template, string expected)
    {
        IHtmlTemplateRenderer renderer = new HtmlTemplateRenderer();
        var model = new { Name = "Ваня" };

        string actual = renderer.RenderFromString(template, model);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow("${name}", "Ваня", "Ваня")]
    [DataRow("<p>${value}</p>", 42, "<p>42</p>")]
    [DataRow("${flag}", true, "True")]
    public void RenderFromString_ScalarModel_SubstitutesItsValue(string template, object model, string expected)
    {
        IHtmlTemplateRenderer renderer = new HtmlTemplateRenderer();

        string actual = renderer.RenderFromString(template, model);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow("<p>Имя: ${Name}</p><p>Возраст: ${Age}</p><p>Группа: ${Group}</p><p>Пол: ${Sex}</p>")]
    [DataRow("<p>Имя: ${user.Name}</p><p>Возраст: ${user.Age}</p><p>Группа: ${user.Group}</p><p>Пол: ${user.Sex}</p>")]
    public void RenderFromString_User_ReturnsCompleteHtmlWithOrWithoutAlias(string template)
    {
        IHtmlTemplateRenderer renderer = new HtmlTemplateRenderer();
        var user = new { Name = "Ваня", Age = 22, Group = "11-541", Sex = true };
        const string expected = "<p>Имя: Ваня</p><p>Возраст: 22</p><p>Группа: 11-541</p><p>Пол: True</p>";

        string actual = renderer.RenderFromString(template, user);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    public void RenderFromString_Book_ReturnsCompleteHtml()
    {
        IHtmlTemplateRenderer renderer = new HtmlTemplateRenderer();
        var book = new { Name = "Солярис", Year = 1961, Author = "Станислав Лем" };
        const string template = "<p>Название книги: ${book.Name}</p><p>Год: ${book.Year}</p><p>Автор: ${book.Author}</p>";
        const string expected = "<p>Название книги: Солярис</p><p>Год: 1961</p><p>Автор: Станислав Лем</p>";

        string actual = renderer.RenderFromString(template, book);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    public void RenderFromString_Pen_ReturnsCompleteHtml()
    {
        IHtmlTemplateRenderer renderer = new HtmlTemplateRenderer();
        var pen = new { Name = "Erich Krause", Price = 100m, Width = 1, Color = "Синяя" };
        const string template = "<p>Название ручки: ${pen.Name}</p><p>Цена: ${pen.Price} рублей</p><p>Ширина: ${pen.Width} мм</p><p>Цвет: ${pen.Color}</p>";
        const string expected = "<p>Название ручки: Erich Krause</p><p>Цена: 100 рублей</p><p>Ширина: 1 мм</p><p>Цвет: Синяя</p>";

        string actual = renderer.RenderFromString(template, pen);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    public void RenderFromString_MultipleModelsAndRepeatedPlaceholder_ResolvesEachValue()
    {
        IHtmlTemplateRenderer renderer = new HtmlTemplateRenderer();
        var model = new
        {
            user = new { Name = "Ваня" },
            book = new { Name = "Солярис", Year = 1961 }
        };
        const string template = "${user.Name}: ${book.Name}, ${book.Year}; ${user.Name}";

        string actual = renderer.RenderFromString(template, model);

        Assert.AreEqual("Ваня: Солярис, 1961; Ваня", actual);
    }

    [TestMethod]
    public void RenderFromString_Bag_ReadsNestedSizeAndMakerProperties()
    {
        IHtmlTemplateRenderer renderer = new HtmlTemplateRenderer();
        var model = new
        {
            bag = new
            {
                Name = "Рюкзак",
                Size = new { Width = 30, Height = 45, Depth = 15 },
                Color = "Синий",
                Maker = new { Code = 147, Name = "Фабрика", City = "Казань" }
            }
        };
        const string template = "${bag.Name}|${bag.Size.Width}x${bag.Size.Height}x${bag.Size.Depth}|${bag.Color}|${bag.Maker.Code}:${bag.Maker.Name}:${bag.Maker.City}";

        string actual = renderer.RenderFromString(template, model);

        Assert.AreEqual("Рюкзак|30x45x15|Синий|147:Фабрика:Казань", actual);
    }

    [TestMethod]
    public void RenderFromString_PrivateProperties_AreAccessibleThroughReflection()
    {
        IHtmlTemplateRenderer renderer = new HtmlTemplateRenderer();
        var model = new PrivateUser("Егор", new PrivateAddress("Казань"));

        string actual = renderer.RenderFromString("${user.Name}, ${user.Address.City}", model);

        Assert.AreEqual("Егор, Казань", actual);
    }

    [TestMethod]
    public void RenderFromString_NullPropertyOrIntermediateObject_ProducesEmptyText()
    {
        IHtmlTemplateRenderer renderer = new HtmlTemplateRenderer();
        var model = new { user = new { Nickname = (string?)null, Address = (PrivateAddress?)null } };

        string actual = renderer.RenderFromString("[${user.Nickname}][${user.Address.City}]", model);

        Assert.AreEqual("[][]", actual);
    }

    [TestMethod]
    [DoNotParallelize]
    public void RenderFromString_DecimalFormatting_IsIndependentOfCurrentCulture()
    {
        IHtmlTemplateRenderer renderer = new HtmlTemplateRenderer();
        var pen = new { Price = 12.5m };
        CultureInfo previousCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ru-RU");

            string actual = renderer.RenderFromString("${pen.Price}", pen);

            Assert.AreEqual("12.5", actual);
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
        }
    }

    [TestMethod]
    public void RenderFromString_ValueContainingTemplateCommands_IsNotExecutedAgain()
    {
        IHtmlTemplateRenderer renderer = new HtmlTemplateRenderer();
        const string injectedText = "$if(user.Active)<b>Нельзя выполнить</b>$endif ${user.Name}";
        var model = new { Value = injectedText };

        string actual = renderer.RenderFromString("<p>${Value}</p>", model);

        Assert.AreEqual("<p>" + injectedText + "</p>", actual);
    }

    [TestMethod]
    public void RenderFromString_UnknownProperty_ThrowsArgumentException()
    {
        IHtmlTemplateRenderer renderer = new HtmlTemplateRenderer();
        var model = new { Name = "Ваня" };

        Assert.Throws<ArgumentException>(() => renderer.RenderFromString("${user.Unknown}", model));
    }

    [TestMethod]
    public void RenderFromString_NullTemplate_ThrowsArgumentNullException()
    {
        IHtmlTemplateRenderer renderer = new HtmlTemplateRenderer();
        var model = new { Name = "Ваня" };

        Assert.Throws<ArgumentNullException>(() => renderer.RenderFromString(null!, model));
    }

    [TestMethod]
    public void RenderFromString_NullModel_ThrowsArgumentNullException()
    {
        IHtmlTemplateRenderer renderer = new HtmlTemplateRenderer();

        Assert.Throws<ArgumentNullException>(() => renderer.RenderFromString("${Name}", null!));
    }

    private sealed class PrivateUser
    {
        private string Name { get; }
        private PrivateAddress Address { get; }

        public PrivateUser(string name, PrivateAddress address)
        {
            Name = name;
            Address = address;
        }
    }

    private sealed class PrivateAddress
    {
        private string City { get; }

        public PrivateAddress(string city)
        {
            City = city;
        }
    }
}
