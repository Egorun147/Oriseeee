using System.Text.RegularExpressions;

namespace MiniTemplateEngine;

internal sealed class TemplateParser
{
    private const string Identifier = @"[\p{L}_][\p{L}\p{N}_]*";
    private const string PropertyPath = Identifier + @"(?:\." + Identifier + @")*";
    private static readonly Regex PathPattern = new(@"\A" + PropertyPath + @"\z", RegexOptions.CultureInvariant);
    private static readonly Regex LoopPattern = new(@"\A\s*var\s+(?<variable>" + Identifier + @")\s+in\s+(?<collection>" + PropertyPath + @")\s*\z", RegexOptions.CultureInvariant);
    private static readonly Regex ConditionPattern = new(@"\A\s*(?<negate>!)?\s*(?<path>" + PropertyPath + @")(?:\s*(?<operation>==|!=)\s*(?<expected>true|false))?\s*\z", RegexOptions.CultureInvariant);
    private readonly string template;
    private int position;

    internal TemplateParser(string template)
    {
        this.template = template;
    }

    internal List<TemplateNode> Parse()
    {
        return ReadNodes(null, false, out _);
    }

    private List<TemplateNode> ReadNodes(string? closingMarker, bool allowElse, out bool endedWithElse)
    {
        var nodes = new List<TemplateNode>();
        endedWithElse = false;
        while (position < template.Length)
        {
            int marker = template.IndexOf('$', position);
            if (marker < 0)
            {
                nodes.Add(new TextNode(template[position..]));
                position = template.Length;
                break;
            }
            if (marker > position)
            {
                nodes.Add(new TextNode(template[position..marker]));
                position = marker;
            }
            if (template.AsSpan(position).StartsWith("${", StringComparison.Ordinal))
            {
                int end = template.IndexOf('}', position + 2);
                if (end < 0) throw new FormatException("У подстановки отсутствует закрывающая }.");
                string path = template[(position + 2)..end].Trim();
                if (!PathPattern.IsMatch(path)) throw new FormatException($"Некорректный путь свойства: {path}.");
                nodes.Add(new ValueNode(path));
                position = end + 1;
            }
            else if (At("$if"))
            {
                TemplateCondition condition = ReadCondition(ReadExpression("$if"));
                List<TemplateNode> yes = ReadNodes("$endif", true, out bool hasElse);
                List<TemplateNode> no = hasElse ? ReadNodes("$endif", false, out _) : new List<TemplateNode>();
                nodes.Add(new IfNode(condition, yes, no));
            }
            else if (At("$foreach"))
            {
                Match header = LoopPattern.Match(ReadExpression("$foreach"));
                if (!header.Success) throw new FormatException("Ожидается $foreach(var item in collection).");
                List<TemplateNode> body = ReadNodes("$endfor", false, out _);
                nodes.Add(new ForEachNode(header.Groups["variable"].Value, header.Groups["collection"].Value, body));
            }
            else if (At("$else"))
            {
                if (!allowElse) throw new FormatException("Маркер $else находится вне своей ветки $if или повторяется.");
                position += "$else".Length;
                endedWithElse = true;
                return nodes;
            }
            else if (At("$endif") || At("$endfor"))
            {
                string actual = At("$endif") ? "$endif" : "$endfor";
                if (actual != closingMarker) throw new FormatException($"Неожиданный маркер {actual}; ожидался {closingMarker ?? "конец шаблона"}.");
                position += actual.Length;
                return nodes;
            }
            else
            {
                nodes.Add(new TextNode("$"));
                position++;
            }
        }
        if (closingMarker != null) throw new FormatException($"Отсутствует закрывающий маркер {closingMarker}.");
        return nodes;
    }

    private bool At(string keyword)
    {
        if (!template.AsSpan(position).StartsWith(keyword, StringComparison.Ordinal)) return false;
        int end = position + keyword.Length;
        return end == template.Length || (!char.IsLetterOrDigit(template[end]) && template[end] != '_');
    }

    private string ReadExpression(string keyword)
    {
        position += keyword.Length;
        while (position < template.Length && char.IsWhiteSpace(template[position])) position++;
        if (position == template.Length || template[position] != '(') throw new FormatException($"После {keyword} ожидается (.");
        int end = template.IndexOf(')', position + 1);
        if (end < 0) throw new FormatException($"У команды {keyword} отсутствует ).");
        string expression = template[(position + 1)..end].Trim();
        position = end + 1;
        return expression;
    }

    private static TemplateCondition ReadCondition(string expression)
    {
        if (expression.Length == 0) throw new FormatException("Условие $if не может быть пустым.");
        Match match = ConditionPattern.Match(expression);
        if (!match.Success) throw new ArgumentException($"Неподдерживаемое условие: {expression}.", nameof(expression));
        bool? expected = match.Groups["expected"].Success ? bool.Parse(match.Groups["expected"].Value) : null;
        return new TemplateCondition(match.Groups["path"].Value, match.Groups["negate"].Success, expected, match.Groups["operation"].Value != "!=");
    }
}
