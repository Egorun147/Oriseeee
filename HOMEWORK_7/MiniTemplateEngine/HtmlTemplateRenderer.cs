using System.Text;

namespace MiniTemplateEngine;

public sealed class HtmlTemplateRenderer : IHtmlTemplateRenderer
{
    public string RenderFromString(string htmlTemplate, object dataModel)
    {
        ArgumentNullException.ThrowIfNull(htmlTemplate);
        ArgumentNullException.ThrowIfNull(dataModel);
        List<TemplateNode> nodes = new TemplateParser(htmlTemplate).Parse();
        var output = new StringBuilder();
        TemplateEvaluator.Render(nodes, new RenderContext(dataModel), output);
        return output.ToString();
    }

    public string RenderFromFile(string filePath, object dataModel)
    {
        ArgumentNullException.ThrowIfNull(filePath);
        ArgumentNullException.ThrowIfNull(dataModel);
        string template = File.ReadAllText(filePath, Encoding.UTF8);
        return RenderFromString(template, dataModel);
    }

    public string RenderToFile(string inputFilePath, string outputFilePath, object dataModel)
    {
        ArgumentNullException.ThrowIfNull(inputFilePath);
        ArgumentNullException.ThrowIfNull(outputFilePath);
        ArgumentNullException.ThrowIfNull(dataModel);
        string result = RenderFromFile(inputFilePath, dataModel);
        File.WriteAllText(outputFilePath, result, new UTF8Encoding(false));
        return result;
    }
}
