using MiniHttpServer.HtmlTemplating;

namespace MiniHttpServer.HtmlTemplating.UnitTests;

[TestClass]
public sealed class TemplateSyntaxTests
{
    private readonly IHtmlTemplateRenderer renderer = new HtmlTemplateRenderer();

    [TestMethod]
    [DataRow("$else")]
    [DataRow("$endif")]
    [DataRow("$endfor")]
    [DataRow("$if(Flag)<p>Нет конца</p>")]
    [DataRow("$foreach(var item in Items)<p>Нет конца</p>")]
    [DataRow("$if(Flag)$endfor")]
    [DataRow("$foreach(var item in Items)$endif")]
    [DataRow("$if(Flag)$else<p>A</p>$else<p>B</p>$endif")]
    [DataRow("$foreach(var item in Items)$else<p>A</p>$endfor")]
    [DataRow("$if(Flag)$foreach(var item in Items)$endif$endfor")]
    public void RenderFromString_UnbalancedOrMisplacedMarkers_ThrowsFormatException(string template)
    {
        var model = new { Flag = true, Items = new[] { new { Name = "Ваня" } } };

        Assert.Throws<FormatException>(() => renderer.RenderFromString(template, model));
    }

    [TestMethod]
    public void RenderFromString_InvalidStructureInUnselectedBranch_StillThrowsFormatException()
    {
        const string template = "$if(Flag)<p>OK</p>$else$foreach(var item in Items)<p>A</p>$endif";
        var model = new { Flag = true, Items = Array.Empty<object>() };

        Assert.Throws<FormatException>(() => renderer.RenderFromString(template, model));
    }

    [TestMethod]
    public void RenderFromString_InvalidStructureInsideEmptyLoop_StillThrowsFormatException()
    {
        const string template = "$foreach(var item in Items)$if(Flag)<p>A</p>$endfor";
        var model = new { Flag = true, Items = Array.Empty<object>() };

        Assert.Throws<FormatException>(() => renderer.RenderFromString(template, model));
    }
}
