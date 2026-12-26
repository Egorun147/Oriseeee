using System.Text.Json;
using System.Text.Json.Serialization;

namespace Game.Shared;

public class GameMessage {
    public const int Port = 8912;
    public const int Finish = 20;
    public const int MaxPlayers = 4;

    // Для локальной игры сервер и клиент работают под одной учётной записью.
    public static readonly string CertificatePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "OrisCerberus", "localhost.cer");

    public string Type { get; set; } = "";
    public string? Name { get; set; }
    public string? Text { get; set; }
    public int PlayerId { get; set; }
    // В Move отправляем выбор игрока. Результат рассчитывает сервер.
    public string? Card { get; set; }
    public bool Strong { get; set; }
    public int TargetId { get; set; }
    public int SecondTargetId { get; set; }
    public int Boat { get; set; }
    public bool Back { get; set; }
    // Ответ по номеру кнопки, начиная с 1. Значение -1 отменяет незавершённый ход.
    public int QuestionId { get; set; }
    public int Answer { get; set; }
    public List<string>? Options { get; set; }

    // Публичная информация о партии и личные сведения получателя.
    public int DogPosition { get; set; }
    public int HuntEnd { get; set; }
    public int Rage { get; set; }
    public int Speed { get; set; }
    public int BoatSize { get; set; }
    public bool ActionPlayed { get; set; }
    public bool BonusPlayed { get; set; }
    public List<string>? Hand { get; set; }
    public string? Secret { get; set; }
    public int CurrentId { get; set; }
    public List<Player>? Players { get; set; }
    public List<GamePoint>? Points { get; set; }
    public GamePoint? Point { get; set; }
    public float? X { get; set; }
    public float? Y { get; set; }

    // По сети отправляем только заполненные поля. У точки координата 0 допустима.
    private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault
    };

    public string ToJson() {
        return JsonSerializer.Serialize(this, JsonOptions);
    }

    public static GameMessage FromJson(string json) {
        GameMessage? message = JsonSerializer.Deserialize<GameMessage>(json);
        if (message == null || string.IsNullOrWhiteSpace(message.Type))
            throw new JsonException("Не указан тип сообщения.");
        return message;
    }
}
