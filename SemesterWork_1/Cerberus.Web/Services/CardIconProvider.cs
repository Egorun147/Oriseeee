using System.Text.Json;

namespace Cerberus.Web.Services;

public class IconToken
{
    public string Icon { get; set; } = "";
    public string Icon2 { get; set; } = "";
    public bool Drop2 { get; set; }
    public bool All { get; set; }
    public string ValueClass { get; set; } = "num";
    public string Value { get; set; } = "";
    public bool HasIcon { get; set; }
    public bool HasIcon2 { get; set; }
}

public class CardIcons
{
    public string Name { get; set; } = "";
    public string SimpleText { get; set; } = "";
    public string CostText { get; set; } = "";
    public string AdvancedText { get; set; } = "";
    public List<IconToken> Simple { get; set; } = new();
    public List<IconToken> Cost { get; set; } = new();
    public List<IconToken> Advanced { get; set; } = new();
}

public interface ICardIconProvider
{
    CardIcons? Find(string cardName);
}

public class JsonCardIconProvider : ICardIconProvider
{
    private readonly Lazy<Dictionary<string, CardIcons>> icons;

    public JsonCardIconProvider() : this(Path.Combine(AppContext.BaseDirectory, "data", "cerberus_cards.json"))
    {
    }

    public JsonCardIconProvider(string path)
    {
        icons = new Lazy<Dictionary<string, CardIcons>>(() => Load(path));
    }

    public CardIcons? Find(string cardName)
    {
        return icons.Value.TryGetValue(cardName.Trim(), out CardIcons? result) ? result : null;
    }

    private static Dictionary<string, CardIcons> Load(string path)
    {
        var result = new Dictionary<string, CardIcons>(StringComparer.OrdinalIgnoreCase);

        try
        {
            if (!File.Exists(path))
            {
                Console.WriteLine("Файл иконок карт не найден: " + path);
                return result;
            }

            List<CardIcons>? cards = JsonSerializer.Deserialize<List<CardIcons>>(File.ReadAllText(path));

            foreach (CardIcons card in cards ?? new List<CardIcons>())
            {
                result[card.Name] = card;
            }
        }
        catch (Exception exception) when (exception is JsonException or IOException)
        {
            Console.WriteLine("Не удалось прочитать иконки карт: " + exception.Message);
        }

        return result;
    }
}
