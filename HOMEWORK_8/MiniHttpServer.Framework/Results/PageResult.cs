using MiniTemplateEngine;

namespace ServerOris.Framework.Results;

public class PageResult : HtmlResult
{
    public PageResult(IHtmlTemplateRenderer renderer, string filePath, object model)
        : this(renderer.RenderFromFile(filePath, model))
    {
    }

    public PageResult(string html) : base(html)
    {
    }
}
