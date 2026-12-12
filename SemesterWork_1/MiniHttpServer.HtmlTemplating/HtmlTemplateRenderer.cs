using System.Text; // Подключает строковый буфер и кодировку UTF-8.

namespace MiniHttpServer.HtmlTemplating; // Помещает реализацию в отдельную библиотеку.

/// <summary>Реализует подстановки свойств, логические условия и вложенные циклы HTML-шаблона.</summary>
/// <remarks>
/// Для отдельного объекта поддерживаются прямой путь ${Name} и псевдоним ${user.Name}.
/// Если первое имя пути не является свойством модели, оно считается псевдонимом корня.
/// Свойства читаются с учётом регистра, включая закрытые свойства учебных моделей.
/// Поддерживаются bool-условия, !, == true/false и != true/false; произвольный C# не выполняется.
/// Цикл принимает IEnumerable, кроме строки; null-коллекция считается пустой.
/// Значения вставляются как есть, без HTML-экранирования; числа форматируются независимо от культуры.
/// </remarks>
public sealed class HtmlTemplateRenderer : IHtmlTemplateRenderer // Предоставляет приложению реализацию общего интерфейса.
{ // Открывает тело класса рендера.
    /// <inheritdoc />
    public string RenderFromString(string htmlTemplate, object dataModel) // Формирует результат из текста и модели.
    { // Открывает тело основного метода.
        ArgumentNullException.ThrowIfNull(htmlTemplate); // Явно отклоняет отсутствующий шаблон.
        ArgumentNullException.ThrowIfNull(dataModel); // Явно отклоняет отсутствующую модель.
        List<TemplateNode> nodes = new TemplateParser(htmlTemplate).Parse(); // Проверяет структуру всех веток и строит дерево.
        var output = new StringBuilder(); // Создаёт буфер для готовой HTML-строки.
        TemplateEvaluator.Render(nodes, new RenderContext(dataModel), output); // Выполняет дерево с изолированными переменными циклов.
        return output.ToString(); // Возвращает готовую разметку вызывающему коду.
    } // Закрывает тело основного метода.

    /// <inheritdoc />
    public string RenderFromFile(string filePath, object dataModel) // Добавляет чтение файла к основной обработке.
    { // Открывает тело файлового метода.
        ArgumentNullException.ThrowIfNull(filePath); // Проверяет наличие пути до обращения к файловой системе.
        ArgumentNullException.ThrowIfNull(dataModel); // Проверяет модель до чтения файла.
        string template = File.ReadAllText(filePath, Encoding.UTF8); // Загружает UTF-8 текст исходного шаблона.
        return RenderFromString(template, dataModel); // Использует общую логику обработки строки.
    } // Закрывает тело файлового метода.

    /// <inheritdoc />
    public string RenderToFile(string inputFilePath, string outputFilePath, object dataModel) // Формирует и сохраняет HTML.
    { // Открывает тело метода сохранения.
        ArgumentNullException.ThrowIfNull(inputFilePath); // Проверяет путь исходного шаблона.
        ArgumentNullException.ThrowIfNull(outputFilePath); // Проверяет путь результата.
        ArgumentNullException.ThrowIfNull(dataModel); // Проверяет модель до операций с файлами.
        string result = RenderFromFile(inputFilePath, dataModel); // Загружает шаблон и обрабатывает его файловым методом.
        File.WriteAllText(outputFilePath, result, new UTF8Encoding(false)); // Сохраняет HTML в UTF-8 без BOM с перезаписью указанного файла.
        return result; // Возвращает именно сохранённый HTML.
    } // Закрывает тело метода сохранения.
} // Закрывает тело класса рендера.
