using System.Text.Json;

namespace Cerberus.Web.Services;

public class HeroActions
{
    public string Name { get; set; } = "";
    public string Color { get; set; } = "";
    public string Image { get; set; } = "";
    public List<string> Cards { get; set; } = new();
    public List<HeroActionPhoto> Photos { get; set; } = new();
}

public class HeroActionPhoto
{
    public string Front { get; set; } = "";
    public string Back { get; set; } = "";
}

public interface IHeroActionProvider
{
    IReadOnlyList<HeroActions> GetAll();
}

public class JsonHeroActionProvider : IHeroActionProvider
{
    private const string PhotoPathPattern = @"\A/images/cards/tts/actions/[a-z0-9-]+\.webp\z";
    private readonly Lazy<IReadOnlyList<HeroActions>> heroes;

    public JsonHeroActionProvider() : this(Path.Combine(AppContext.BaseDirectory, "data", "hero_actions.json"))
    {
    }

    public JsonHeroActionProvider(string path)
    {
        heroes = new Lazy<IReadOnlyList<HeroActions>>(() => Load(path));
    }

    public IReadOnlyList<HeroActions> GetAll() => heroes.Value;

    private static IReadOnlyList<HeroActions> Load(string path)
    {
        try
        {
            if (!File.Exists(path))
            {
                Console.WriteLine("Файл карт действий героев не найден: " + path);
                return Array.Empty<HeroActions>();
            }

            List<HeroActions> loaded = JsonSerializer.Deserialize<List<HeroActions>>(File.ReadAllText(path)) ?? new();

            foreach (HeroActions hero in loaded)
            {
                if (!ValidationPatterns.IsMatch(hero.Color, "^#[0-9a-fA-F]{3,6}$"))
                {
                    hero.Color = "#9aa3ad";
                }

                for (int index = 0; index < hero.Cards.Count; index++)
                {
                    hero.Cards[index] = HtmlSanitizer.Sanitize(hero.Cards[index]);
                }

                var validPhotos = new List<HeroActionPhoto>();
                foreach (HeroActionPhoto photo in hero.Photos)
                {
                    if (ValidationPatterns.IsMatch(photo.Front, PhotoPathPattern) &&
                        ValidationPatterns.IsMatch(photo.Back, PhotoPathPattern))
                    {
                        validPhotos.Add(photo);
                    }
                }

                hero.Photos = validPhotos;
            }

            return loaded;
        }
        catch (Exception exception) when (exception is JsonException or IOException)
        {
            Console.WriteLine("Не удалось прочитать карты действий героев: " + exception.Message);
            return Array.Empty<HeroActions>();
        }
    }
}
