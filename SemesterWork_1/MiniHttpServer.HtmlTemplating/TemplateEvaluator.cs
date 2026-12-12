using System.Collections; // Подключает перебор коллекций любого типа через IEnumerable.
using System.Globalization; // Подключает независимое от языка системы форматирование чисел.
using System.Text; // Подключает эффективное накопление результирующей строки.

namespace MiniHttpServer.HtmlTemplating; // Помещает выполнение шаблона в библиотеку.

/// <summary>Выполняет уже разобранные узлы с заданной моделью.</summary>
internal static class TemplateEvaluator // Отделяет формирование HTML от разбора структуры.
{ // Открывает тело исполнителя шаблона.
    /// <summary>Добавляет результат обработки узлов в общий текстовый буфер.</summary>
    /// <param name="nodes">Узлы текущего уровня.</param>
    /// <param name="context">Данные и доступные переменные.</param>
    /// <param name="output">Буфер готового HTML.</param>
    internal static void Render(IEnumerable<TemplateNode> nodes, RenderContext context, StringBuilder output) // Обрабатывает любой уровень вложенности одинаковым способом.
    { // Открывает тело формирования результата.
        foreach (TemplateNode node in nodes) // Последовательно обрабатывает фрагменты исходного шаблона.
        { // Открывает цикл обработки узлов.
            switch (node) // Выбирает действие по типу фрагмента.
            { // Открывает выбор типа узла.
                case TextNode text: // Обрабатывает обычный текст.
                    output.Append(text.Text); // Добавляет HTML без изменений.
                    break; // Завершает обработку текстового узла.
                case ValueNode value: // Обрабатывает подстановку свойства.
                    output.Append(Convert.ToString(context.Resolve(value.Path), CultureInfo.InvariantCulture)); // Добавляет значение; null превращается в пустой текст.
                    break; // Завершает обработку подстановки без повторного разбора вставленных данных.
                case IfNode condition: // Обрабатывает условный блок.
                    Render(EvaluateCondition(condition.Condition, context) ? condition.TrueBranch : condition.FalseBranch, context, output); // Выполняет только выбранную ветку.
                    break; // Завершает обработку условия.
                case ForEachNode loop: // Обрабатывает цикл по коллекции.
                    object? source = context.Resolve(loop.CollectionPath); // Получает коллекцию из текущей области данных.
                    if (source is null) break; // Считает отсутствующую коллекцию пустой.
                    if (source is string || source is not IEnumerable collection) throw new ArgumentException($"'{loop.CollectionPath}' должно быть коллекцией, отличной от строки."); // Проверяет возможность осмысленного перебора.
                    foreach (object? item in collection) // Перебирает элементы в исходном порядке.
                    { // Открывает тело перебора коллекции.
                        Render(loop.Body, context.WithVariable(loop.Variable, item), output); // Выполняет тело в отдельной области переменной текущего элемента.
                    } // Закрывает тело перебора коллекции.
                    break; // Завершает обработку цикла.
            } // Закрывает выбор типа узла.
        } // Закрывает цикл обработки узлов.
    } // Закрывает тело формирования результата.

    /// <summary>Получает bool-значение и применяет разрешённые логические операции.</summary>
    /// <param name="condition">Разобранное условие.</param>
    /// <param name="context">Данные текущей области.</param>
    /// <returns>Результат проверки условия.</returns>
    /// <exception cref="ArgumentException">Прочитанное свойство не является bool.</exception>
    private static bool EvaluateCondition(TemplateCondition condition, RenderContext context) // Вычисляет условие без исполнения произвольного кода.
    { // Открывает тело проверки условия.
        object? value = bool.TryParse(condition.Path, out bool literal) ? literal : context.Resolve(condition.Path); // Поддерживает bool-свойство и литералы true/false.
        if (value is not bool result) throw new ArgumentException($"Условие '{condition.Path}' должно ссылаться на bool-свойство."); // Отклоняет числа, строки и null вместо логического значения.
        if (condition.Negate) result = !result; // Применяет отрицание, если оно записано в шаблоне.
        if (condition.Expected.HasValue) result = condition.Equality ? result == condition.Expected.Value : result != condition.Expected.Value; // При необходимости выполняет сравнение с true или false.
        return result; // Возвращает выбранную логическую ветку.
    } // Закрывает тело проверки условия.
} // Закрывает класс исполнителя.
