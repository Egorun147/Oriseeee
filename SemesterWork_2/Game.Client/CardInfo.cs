using System.Text.Json;
using Game.Shared;

namespace Game.Client;

public class CardInfo {
    public string Title { get; set; } = "";
    public string Top { get; set; } = "";
    public string Bottom { get; set; } = "";
    public string Key { get; private set; } = "";
    public string Image { get; private set; } = "";

    private static readonly Dictionary<string, CardInfo> cards = new();

    // Один раз читаем подписи. Цену и результат хода проверяет сервер.
    static CardInfo() {
        string folder = Path.Combine(AppContext.BaseDirectory, "Cards");
        foreach (string path in Directory.GetFiles(folder, "*.json")) {
            string file = Path.GetFileNameWithoutExtension(path);
            CardInfo? card = JsonSerializer.Deserialize<CardInfo>(File.ReadAllText(path));
            if (card == null)
                throw new InvalidDataException(path);
            card.Image = file + ".png";
            card.Key = card.Title;
            if (char.IsDigit(file[0]))
                card.Key = file;
            cards.Add(card.Key, card);
        }
    }

    public static CardInfo Action(Player me, int number) {
        string[] heroes = { "corgi", "adventurer", "pink", "green" };
        string side = "_front";
        if (me.Caught)
            side = "_back";
        CardInfo card = cards[number + side];
        // Текст общий, но картинка зависит от места игрока.
        return new CardInfo {
            Key = number.ToString(), Image = heroes[me.Seat] + "_" + card.Image,
            Title = card.Title, Top = card.Top, Bottom = card.Bottom
        };
    }

    public static CardInfo Bonus(string name) {
        if (!cards.ContainsKey(name))
            throw new InvalidDataException("Неизвестная карта " + name);
        return cards[name];
    }
}
