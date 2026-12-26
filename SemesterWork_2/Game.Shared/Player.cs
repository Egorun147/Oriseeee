namespace Game.Shared;

public class Player {
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Color { get; set; } = "";
    public int Position { get; set; }
    public int Seat { get; set; }
    public bool Caught { get; set; }
    public bool Out { get; set; }
    public List<int> Used { get; set; } = new List<int>();
    public int CardCount { get; set; }

    // Если бонус заполнил шкалу, из четырёх действий можно оплатить только «Помощь».
    public bool NoAffordableAction(int rage, int speed) {
        if (Caught || rage < 9) return false;
        return Used.Contains(3) || (speed == 8 && CardCount == 0);
    }

    public static Player? Find(List<Player> players, int id) {
        foreach (Player player in players)
            if (player.Id == id) return player;
        return null;
    }
}
