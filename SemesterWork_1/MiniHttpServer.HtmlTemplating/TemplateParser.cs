using System.Text.RegularExpressions; // Подключает регулярные выражения для проверки небольших конструкций.

namespace MiniHttpServer.HtmlTemplating; // Помещает парсер в пространство библиотеки.

/// <summary>Преобразует текст шаблона в дерево вложенных блоков.</summary>
internal sealed class TemplateParser // Отделяет разбор структуры от получения данных модели.
{ // Открывает тело класса парсера.
    private const string Identifier = @"[\p{L}_][\p{L}\p{N}_]*"; // Задаёт допустимое имя свойства или переменной.
    private const string PropertyPath = Identifier + @"(?:\." + Identifier + @")*"; // Разрешает последовательность свойств через точку.
    private static readonly Regex PathPattern = new(@"\A" + PropertyPath + @"\z", RegexOptions.CultureInvariant); // Проверяет всю строку пути.
    private static readonly Regex LoopPattern = new(@"\A\s*var\s+(?<variable>" + Identifier + @")\s+in\s+(?<collection>" + PropertyPath + @")\s*\z", RegexOptions.CultureInvariant); // Разбирает заголовок foreach.
    private static readonly Regex ConditionPattern = new(@"\A\s*(?<negate>!)?\s*(?<path>" + PropertyPath + @")(?:\s*(?<operation>==|!=)\s*(?<expected>true|false))?\s*\z", RegexOptions.CultureInvariant); // Разрешает bool-путь, отрицание и сравнение с bool.
    private readonly string template; // Хранит исходный текст текущего шаблона.
    private int position; // Указывает на следующий ещё не разобранный символ.

    /// <summary>Создаёт парсер одного шаблона.</summary>
    /// <param name="template">Исходная строка шаблона.</param>
    internal TemplateParser(string template) // Принимает уже проверенную на null строку.
    { // Открывает тело конструктора.
        this.template = template; // Запоминает строку для последовательного разбора.
    } // Закрывает тело конструктора.

    /// <summary>Разбирает все блоки, включая невыбранные ветки условий.</summary>
    /// <returns>Узлы верхнего уровня.</returns>
    /// <exception cref="FormatException">Нарушена структура шаблона.</exception>
    /// <exception cref="ArgumentException">Использовано неподдерживаемое выражение условия.</exception>
    internal List<TemplateNode> Parse() // Запускает разбор без ожидаемого закрывающего маркера.
    { // Открывает тело метода.
        return ReadNodes(null, false, out _); // Возвращает полное дерево шаблона.
    } // Закрывает тело метода.

    /// <summary>Читает узлы до конца шаблона либо конца текущего блока.</summary>
    /// <param name="closingMarker">Ожидаемый закрывающий маркер или null на верхнем уровне.</param>
    /// <param name="allowElse">Разрешён ли else для текущего if.</param>
    /// <param name="endedWithElse">Показывает, остановилось ли чтение на else.</param>
    /// <returns>Узлы текущего блока.</returns>
    private List<TemplateNode> ReadNodes(string? closingMarker, bool allowElse, out bool endedWithElse) // Рекурсивный вызов создаёт отдельный уровень вложенности.
    { // Открывает тело метода чтения блока.
        var nodes = new List<TemplateNode>(); // Создаёт список узлов текущего уровня.
        endedWithElse = false; // По умолчанию блок не заканчивается на else.
        while (position < template.Length) // Продолжает чтение, пока в шаблоне остаются символы.
        { // Открывает цикл чтения.
            int marker = template.IndexOf('$', position); // Находит начало следующей возможной команды.
            if (marker < 0) // Проверяет, остался ли только обычный текст.
            { // Открывает обработку последнего текстового фрагмента.
                nodes.Add(new TextNode(template[position..])); // Сохраняет оставшийся текст.
                position = template.Length; // Переводит указатель в конец строки.
                break; // Завершает чтение этого уровня.
            } // Закрывает обработку текстового остатка.
            if (marker > position) // Проверяет наличие текста перед командой.
            { // Открывает обработку обычного текста.
                nodes.Add(new TextNode(template[position..marker])); // Добавляет текст без изменений.
                position = marker; // Переводит указатель на символ доллара.
            } // Закрывает обработку текста перед командой.
            if (template.AsSpan(position).StartsWith("${", StringComparison.Ordinal)) // Распознаёт подстановку свойства.
            { // Открывает обработку подстановки.
                int end = template.IndexOf('}', position + 2); // Ищет конец пути свойства.
                if (end < 0) throw new FormatException("У подстановки отсутствует закрывающая }."); // Отклоняет незавершённую подстановку.
                string path = template[(position + 2)..end].Trim(); // Извлекает путь без внешних пробелов.
                if (!PathPattern.IsMatch(path)) throw new FormatException($"Некорректный путь свойства: {path}."); // Запрещает пустые и повреждённые пути.
                nodes.Add(new ValueNode(path)); // Добавляет узел подстановки.
                position = end + 1; // Продолжает чтение после закрывающей скобки.
            } // Закрывает обработку подстановки.
            else if (At("$if")) // Распознаёт начало условного блока.
            { // Открывает обработку if.
                TemplateCondition condition = ReadCondition(ReadExpression("$if")); // Разбирает допустимое логическое выражение.
                List<TemplateNode> yes = ReadNodes("$endif", true, out bool hasElse); // Читает ветку до соответствующего else или endif.
                List<TemplateNode> no = hasElse ? ReadNodes("$endif", false, out _) : new List<TemplateNode>(); // При наличии else читает вторую ветку.
                nodes.Add(new IfNode(condition, yes, no)); // Сохраняет условие вместе с обеими ветками.
            } // Закрывает обработку if.
            else if (At("$foreach")) // Распознаёт начало цикла.
            { // Открывает обработку foreach.
                Match header = LoopPattern.Match(ReadExpression("$foreach")); // Извлекает имя переменной и путь коллекции.
                if (!header.Success) throw new FormatException("Ожидается $foreach(var item in collection)."); // Отклоняет неправильный заголовок цикла.
                List<TemplateNode> body = ReadNodes("$endfor", false, out _); // Читает вложенное тело до своего endfor.
                nodes.Add(new ForEachNode(header.Groups["variable"].Value, header.Groups["collection"].Value, body)); // Сохраняет разобранный цикл.
            } // Закрывает обработку foreach.
            else if (At("$else")) // Распознаёт разделитель веток.
            { // Открывает обработку else.
                if (!allowElse) throw new FormatException("Маркер $else находится вне своей ветки $if или повторяется."); // Запрещает чужой либо второй else.
                position += "$else".Length; // Пропускает разделитель.
                endedWithElse = true; // Сообщает вызывающему уровню о второй ветке.
                return nodes; // Возвращает только узлы первой ветки.
            } // Закрывает обработку else.
            else if (At("$endif") || At("$endfor")) // Распознаёт закрывающий маркер.
            { // Открывает обработку конца блока.
                string actual = At("$endif") ? "$endif" : "$endfor"; // Определяет фактический вид закрытия.
                if (actual != closingMarker) throw new FormatException($"Неожиданный маркер {actual}; ожидался {closingMarker ?? "конец шаблона"}."); // Проверяет правильность вложенности.
                position += actual.Length; // Пропускает закрывающий маркер текущего блока.
                return nodes; // Возвращает узлы законченного блока.
            } // Закрывает обработку конца блока.
            else // Обрабатывает доллар, который не является командой шаблона.
            { // Открывает обработку обычного доллара.
                nodes.Add(new TextNode("$")); // Сохраняет символ как часть HTML или другого текста.
                position++; // Продолжает чтение со следующего символа.
            } // Закрывает обработку обычного доллара.
        } // Закрывает цикл чтения.
        if (closingMarker != null) throw new FormatException($"Отсутствует закрывающий маркер {closingMarker}."); // Отклоняет незакрытый блок.
        return nodes; // Возвращает узлы законченного шаблона.
    } // Закрывает тело метода чтения блока.

    /// <summary>Проверяет имя команды с учётом границы идентификатора.</summary>
    /// <param name="keyword">Проверяемый маркер.</param>
    /// <returns>True, если в текущей позиции находится именно эта команда.</returns>
    private bool At(string keyword) // Отличает $if от обычного текста вроде $iframe.
    { // Открывает тело проверки команды.
        if (!template.AsSpan(position).StartsWith(keyword, StringComparison.Ordinal)) return false; // Сравнивает начало без изменения регистра.
        int end = position + keyword.Length; // Вычисляет позицию сразу после имени команды.
        return end == template.Length || (!char.IsLetterOrDigit(template[end]) && template[end] != '_'); // Проверяет, что имя не продолжается.
    } // Закрывает тело проверки команды.

    /// <summary>Читает выражение команды в круглых скобках.</summary>
    /// <param name="keyword">Имя уже найденной команды.</param>
    /// <returns>Содержимое круглых скобок.</returns>
    private string ReadExpression(string keyword) // Отделяет заголовок команды от её тела.
    { // Открывает тело чтения выражения.
        position += keyword.Length; // Пропускает имя команды.
        while (position < template.Length && char.IsWhiteSpace(template[position])) position++; // Разрешает пробел перед скобкой.
        if (position == template.Length || template[position] != '(') throw new FormatException($"После {keyword} ожидается (."); // Проверяет открывающую скобку.
        int end = template.IndexOf(')', position + 1); // Ищет закрывающую скобку заголовка.
        if (end < 0) throw new FormatException($"У команды {keyword} отсутствует )."); // Отклоняет незавершённый заголовок.
        string expression = template[(position + 1)..end].Trim(); // Сохраняет содержимое скобок.
        position = end + 1; // Перемещает указатель к телу команды.
        return expression; // Возвращает извлечённое выражение.
    } // Закрывает тело чтения выражения.

    /// <summary>Разбирает bool-условие без выполнения произвольного C#.</summary>
    /// <param name="expression">Текст внутри $if(...).</param>
    /// <returns>Путь и разрешённые логические операции.</returns>
    private static TemplateCondition ReadCondition(string expression) // Преобразует условие в простые данные.
    { // Открывает тело разбора условия.
        if (expression.Length == 0) throw new FormatException("Условие $if не может быть пустым."); // Отклоняет пустой заголовок.
        Match match = ConditionPattern.Match(expression); // Проверяет поддерживаемую форму выражения.
        if (!match.Success) throw new ArgumentException($"Неподдерживаемое условие: {expression}.", nameof(expression)); // Объясняет ошибку неподдерживаемого выражения.
        bool? expected = match.Groups["expected"].Success ? bool.Parse(match.Groups["expected"].Value) : null; // Читает правую часть сравнения при её наличии.
        return new TemplateCondition(match.Groups["path"].Value, match.Groups["negate"].Success, expected, match.Groups["operation"].Value != "!="); // Сохраняет путь, отрицание и вид сравнения.
    } // Закрывает тело разбора условия.
} // Закрывает класс парсера.
