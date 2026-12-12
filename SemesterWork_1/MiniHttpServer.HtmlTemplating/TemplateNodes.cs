namespace MiniHttpServer.HtmlTemplating; // Объединяет узлы разобранного шаблона в пространстве библиотеки.

/// <summary>Общий тип фрагмента шаблона.</summary>
internal abstract record TemplateNode; // Позволяет хранить разные фрагменты в одном списке.

/// <summary>Обычный текст, который переносится в результат без обработки.</summary>
/// <param name="Text">Текст фрагмента.</param>
internal sealed record TextNode(string Text) : TemplateNode; // Сохраняет обычную HTML-разметку.

/// <summary>Подстановка значения свойства.</summary>
/// <param name="Path">Путь к значению модели или переменной цикла.</param>
internal sealed record ValueNode(string Path) : TemplateNode; // Сохраняет путь из конструкции ${...}.

/// <summary>Описание логического условия.</summary>
/// <param name="Path">Путь к bool-свойству либо логический литерал.</param>
/// <param name="Negate">Нужно ли применить отрицание к значению.</param>
/// <param name="Expected">Значение для сравнения либо null при отсутствии сравнения.</param>
/// <param name="Equality">True для ==, false для !=.</param>
internal sealed record TemplateCondition(string Path, bool Negate, bool? Expected, bool Equality); // Хранит разобранное условие без выполнения C#-кода.

/// <summary>Условный блок с двумя возможными ветками.</summary>
/// <param name="Condition">Логическое условие выбора.</param>
/// <param name="TrueBranch">Узлы при истинном условии.</param>
/// <param name="FalseBranch">Узлы при ложном условии.</param>
internal sealed record IfNode(TemplateCondition Condition, List<TemplateNode> TrueBranch, List<TemplateNode> FalseBranch) : TemplateNode; // Связывает условие с его ветками.

/// <summary>Цикл по элементам коллекции.</summary>
/// <param name="Variable">Имя переменной текущего элемента.</param>
/// <param name="CollectionPath">Путь к перебираемой коллекции.</param>
/// <param name="Body">Узлы тела цикла.</param>
internal sealed record ForEachNode(string Variable, string CollectionPath, List<TemplateNode> Body) : TemplateNode; // Хранит цикл и вложенные в него конструкции.
