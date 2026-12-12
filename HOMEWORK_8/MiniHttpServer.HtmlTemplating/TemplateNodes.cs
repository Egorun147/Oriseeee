namespace MiniTemplateEngine;

internal abstract record TemplateNode;

internal sealed record TextNode(string Text) : TemplateNode;

internal sealed record ValueNode(string Path) : TemplateNode;

internal sealed record TemplateCondition(string Path, bool Negate, bool? Expected, bool Equality);

internal sealed record IfNode(TemplateCondition Condition, List<TemplateNode> TrueBranch, List<TemplateNode> FalseBranch) : TemplateNode;

internal sealed record ForEachNode(string Variable, string CollectionPath, List<TemplateNode> Body) : TemplateNode;
