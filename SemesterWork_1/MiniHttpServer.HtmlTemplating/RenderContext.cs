using System.Collections; // Подключает общий интерфейс коллекций и словарей.
using System.Reflection; // Подключает доступ к свойствам через рефлексию.

namespace MiniHttpServer.HtmlTemplating; // Помещает контекст данных в библиотеку.

/// <summary>Хранит корневую модель и локальные переменные текущего уровня цикла.</summary>
internal sealed class RenderContext // Изолирует переменные вложенных циклов друг от друга.
{ // Открывает тело класса контекста.
    private readonly object model; // Сохраняет неизменную корневую модель.
    private readonly IReadOnlyDictionary<string, object?> variables; // Хранит доступные переменные циклов.

    /// <summary>Создаёт контекст рендера.</summary>
    /// <param name="model">Корневая модель данных.</param>
    /// <param name="variables">Переменные внешних циклов либо null.</param>
    internal RenderContext(object model, IReadOnlyDictionary<string, object?>? variables = null) // Принимает модель и необязательную область переменных.
    { // Открывает тело конструктора.
        this.model = model; // Сохраняет ссылку на модель без её изменения.
        this.variables = variables ?? new Dictionary<string, object?>(StringComparer.Ordinal); // Создаёт пустую область для верхнего уровня.
    } // Закрывает тело конструктора.

    /// <summary>Создаёт дочернюю область с переменной текущего элемента.</summary>
    /// <param name="name">Имя переменной цикла.</param>
    /// <param name="value">Текущий элемент коллекции.</param>
    /// <returns>Отдельный контекст, сохраняющий внешние переменные.</returns>
    internal RenderContext WithVariable(string name, object? value) // Создаёт область, которая не изменяет родительскую.
    { // Открывает тело создания области.
        var local = new Dictionary<string, object?>(variables, StringComparer.Ordinal); // Копирует доступные переменные внешнего уровня.
        local[name] = value; // Устанавливает или локально затеняет переменную текущего цикла.
        return new RenderContext(model, local); // Возвращает новый контекст с той же корневой моделью.
    } // Закрывает тело создания области.

    /// <summary>Последовательно получает значение по пути свойств.</summary>
    /// <param name="path">Путь вида Name, user.Name или bag.Maker.City.</param>
    /// <returns>Значение свойства либо null при null на промежуточном шаге.</returns>
    /// <exception cref="ArgumentException">У объекта нет требуемого свойства.</exception>
    internal object? Resolve(string path) // Обрабатывает одинаково подстановки, условия и коллекции.
    { // Открывает тело получения значения.
        string[] parts = path.Split('.'); // Разделяет вложенный путь на отдельные имена.
        if (!variables.TryGetValue(parts[0], out object? current) && !TryReadProperty(model, parts[0], out current)) // Ищет переменную цикла, затем настоящее свойство корня.
        { // Открывает обработку имени, не найденного среди переменных и свойств.
            if (parts.Length == 1 && model is not string and not decimal and not Enum && !model.GetType().IsPrimitive && model is not IEnumerable) throw new ArgumentException($"Свойство '{parts[0]}' не найдено в пути '{path}'.", nameof(path)); // Отклоняет неизвестное одиночное свойство сложного объекта.
            current = model; // Использует простое значение либо пропускает первое имя-псевдоним в составном пути.
        } // Закрывает обработку псевдонима или простого значения.
        for (int index = 1; index < parts.Length; index++) // Последовательно проходит оставшиеся уровни пути.
        { // Открывает цикл перехода к вложенным свойствам.
            if (current is null) return null; // Прерывает проход по отсутствующему промежуточному объекту.
            if (!TryReadProperty(current, parts[index], out object? next)) throw new ArgumentException($"Свойство '{parts[index]}' не найдено в пути '{path}'.", nameof(path)); // Отклоняет отсутствующее вложенное свойство.
            current = next; // Переходит к прочитанному значению.
        } // Закрывает цикл перехода к вложенным свойствам.
        return current; // Возвращает конечное значение пути.
    } // Закрывает тело получения значения.

    /// <summary>Читает обычное свойство или элемент словаря по имени.</summary>
    /// <param name="instance">Объект, у которого читается свойство.</param>
    /// <param name="name">Точное имя свойства с учётом регистра.</param>
    /// <param name="value">Прочитанное значение.</param>
    /// <returns>True, если доступное для чтения свойство найдено.</returns>
    private static bool TryReadProperty(object instance, string name, out object? value) // Поддерживает закрытые свойства учебных моделей.
    { // Открывает тело чтения свойства.
        if (instance is IDictionary dictionary && dictionary.Contains(name)) // Проверяет словарь с ключами-именами.
        { // Открывает чтение значения словаря.
            value = dictionary[name]; // Получает значение существующего ключа.
            return true; // Сообщает об успешном чтении.
        } // Закрывает чтение значения словаря.
        for (Type? type = instance.GetType(); type != null; type = type.BaseType) // Просматривает текущий тип и его базовые классы.
        { // Открывает цикл поиска свойства в иерархии.
            PropertyInfo? property = type.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly); // Ищет публичное или закрытое свойство экземпляра.
            if (property == null || property.GetGetMethod(true) == null || property.GetIndexParameters().Length != 0) continue; // Пропускает отсутствующие свойства, свойства без getter и индексаторы.
            value = property.GetValue(instance); // Получает значение через рефлексию.
            return true; // Сообщает, что свойство найдено.
        } // Закрывает цикл поиска свойства.
        value = null; // Устанавливает пустой результат неудачного поиска.
        return false; // Сообщает об отсутствии подходящего свойства.
    } // Закрывает тело чтения свойства.
} // Закрывает класс контекста.
