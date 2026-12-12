using MiniTemplateEngine;

namespace MiniTemplateEngine.Tests;

[TestClass]
public sealed class TemplateSyntaxTests
{
    private readonly IHtmlTemplateRenderer renderer = new HtmlTemplateRenderer();

    [TestMethod]
    [DataRow("$else")]
    [DataRow("$endif")]
    [DataRow("$if(Flag)<p>Нет конца</p>")]
    [DataRow("$foreach(var item in Items)<p>Нет конца</p>")]
    [DataRow("$if(Flag)$endfor")]
    public void RenderFromString_UnbalancedOrMisplacedMarkers_ThrowsFormatException(string template)
    {
        var model = new { Flag = true, Items = new[] { new { Name = "Ваня" } } };

        Assert.Throws<FormatException>(() => renderer.RenderFromString(template, model));
    }
}
