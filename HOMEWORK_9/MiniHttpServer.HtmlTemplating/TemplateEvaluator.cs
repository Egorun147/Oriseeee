using System.Collections;
using System.Globalization;
using System.Text;

namespace MiniTemplateEngine;

internal static class TemplateEvaluator
{
    internal static void Render(IEnumerable<TemplateNode> nodes, RenderContext context, StringBuilder output)
    {
        foreach (TemplateNode node in nodes)
        {
            switch (node)
            {
                case TextNode text:
                    output.Append(text.Text);
                    break;
                case ValueNode value:
                    output.Append(Convert.ToString(context.Resolve(value.Path), CultureInfo.InvariantCulture));
                    break;
                case IfNode condition:
                    Render(EvaluateCondition(condition.Condition, context) ? condition.TrueBranch : condition.FalseBranch, context, output);
                    break;
                case ForEachNode loop:
                    object? source = context.Resolve(loop.CollectionPath);
                    if (source is null) break;
                    if (source is string || source is not IEnumerable collection) throw new ArgumentException($"'{loop.CollectionPath}' должно быть коллекцией, отличной от строки.");
                    foreach (object? item in collection)
                    {
                        Render(loop.Body, context.WithVariable(loop.Variable, item), output);
                    }
                    break;
            }
        }
    }

    private static bool EvaluateCondition(TemplateCondition condition, RenderContext context)
    {
        object? value = bool.TryParse(condition.Path, out bool literal) ? literal : context.Resolve(condition.Path);
        if (value is not bool result) throw new ArgumentException($"Условие '{condition.Path}' должно ссылаться на bool-свойство.");
        if (condition.Negate) result = !result;
        if (condition.Expected.HasValue) result = condition.Equality ? result == condition.Expected.Value : result != condition.Expected.Value;
        return result;
    }
}
