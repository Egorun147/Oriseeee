namespace MiniHttpServer.HtmlTemplating; // Определяет пространство имён публичного интерфейса библиотеки.

/// <summary>Формирует HTML по строковому или файловому шаблону и модели данных.</summary>
/// <remarks>
/// Поддерживает ${Property}, ${object.Property.Property}, $if/$else/$endif и $foreach/$endfor.
/// Условия и циклы могут вкладываться друг в друга. Подставленные значения не разбираются повторно.
/// </remarks>
public interface IHtmlTemplateRenderer // Задаёт общий контракт для приложения и тестов.
{ // Открывает тело интерфейса.
    /// <summary>Обрабатывает строку шаблона, включая вложенные условия и циклы.</summary>
    /// <param name="htmlTemplate">Текст шаблона.</param>
    /// <param name="dataModel">Корневая модель, значения которой читаются через рефлексию.</param>
    /// <returns>Готовый HTML; null-свойства подставляются как пустой текст.</returns>
    /// <exception cref="ArgumentNullException">Шаблон или модель равны null.</exception>
    /// <exception cref="FormatException">Повреждена структура команд или подстановок.</exception>
    /// <exception cref="ArgumentException">Не найдено свойство либо условие или коллекция имеют неподходящий тип.</exception>
    string RenderFromString(string htmlTemplate, object dataModel); // Объявляет основной метод формирования HTML.

    /// <summary>Читает UTF-8 шаблон из файла и обрабатывает его с указанной моделью.</summary>
    /// <param name="filePath">Путь к существующему файлу шаблона.</param>
    /// <param name="dataModel">Модель данных.</param>
    /// <returns>Готовый HTML из файла шаблона.</returns>
    /// <exception cref="ArgumentNullException">Путь или модель равны null.</exception>
    /// <exception cref="IOException">Файл отсутствует или недоступен для чтения.</exception>
    string RenderFromFile(string filePath, object dataModel); // Объявляет загрузку и обработку файлового шаблона.

    /// <summary>Читает шаблон, формирует HTML и записывает его в UTF-8 без BOM.</summary>
    /// <param name="inputFilePath">Путь к исходному файлу шаблона.</param>
    /// <param name="outputFilePath">Путь результата; существующий файл перезаписывается.</param>
    /// <param name="dataModel">Модель данных.</param>
    /// <returns>Тот же HTML, который записан в файл результата.</returns>
    /// <exception cref="ArgumentNullException">Любой из аргументов равен null.</exception>
    /// <exception cref="IOException">Не удалось прочитать шаблон или записать результат.</exception>
    string RenderToFile(string inputFilePath, string outputFilePath, object dataModel); // Объявляет обработку с сохранением результата.
} // Закрывает тело интерфейса.
