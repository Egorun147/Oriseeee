namespace Game.Shared;

// Метка хранит собственный цвет даже после выхода владельца.
public class GamePoint {
    public int PlayerId { get; set; }
    public string Color { get; set; } = "";
    public float X { get; set; }
    public float Y { get; set; }
}
