using Game.Shared;

namespace Game.Server;

public partial class GameState {
    private readonly string[] colors = { "#FFAE49", "#67C8FF", "#FF82C1", "#86E483" };
    private readonly int[] boats = { 1, 2, 3 };
    private readonly string[] secrets = new string[4];
    private readonly Player[] seats = new Player[4];
    private readonly List<Player> caughtThisTurn = new List<Player>();
    private int nextId = 1;
    private int turnSeat;
    private int captured;

    public List<Player> Players { get; } = new List<Player>();
    public List<GamePoint> Points { get; } = new List<GamePoint>();
    public int DogPosition { get; private set; }
    public int HuntEnd { get; private set; }
    public int Rage { get; private set; }
    public int Speed { get; private set; }
    public int BoatSize { get; private set; }
    public bool ActionPlayed { get; private set; }
    public bool BonusPlayed { get; private set; }
    public string Result { get; private set; } = "";
    public string LastEvent { get; private set; } = "";

    public int CurrentId {
        get {
            if (Players.Count < GameMessage.MaxPlayers || Result != "") return 0;
            return seats[turnSeat].Id;
        }
    }

    // В обычной игре лодки случайны. В тесте можно задать первую лодку.
    public GameState(int firstBoat = 0) {
        Reset();
        if (firstBoat >= 1 && firstBoat <= 3) {
            int index = Array.IndexOf(boats, firstBoat);
            boats[index] = boats[0];
            boats[0] = firstBoat;
        }
    }

    private void Reset() {
        Random.Shared.Shuffle(boats);
        for (int i = 0; i < seats.Length; i++) {
            seats[i] = new Player { Seat = i, Position = 2, Color = colors[i] };
            secrets[i] = "";
            hands[i].Clear();
        }
        PrepareDecks();
        Points.Clear();
        caughtThisTurn.Clear();
        turnSeat = 0;
        captured = 0;
        DogPosition = 0;
        HuntEnd = 0;
        BoatSize = 0;
        Rage = 3;
        Speed = 3;
        ActionPlayed = false;
        BonusPlayed = false;
        Result = "";
        LastEvent = "";
    }

    // Методы возвращают текст ошибки или null, если всё получилось.
    public string? Join(string name, out Player? player) {
        player = null;
        if (Players.Count == GameMessage.MaxPlayers) return "Все четыре места заняты.";
        if (Result != "") return "Партия завершена. Дождитесь выхода всех игроков.";

        name = name.Trim();
        if (name.Length < 1 || name.Length > 16) return "Введите имя длиной от 1 до 16 символов.";
        foreach (char symbol in name) {
            if (char.IsControl(symbol)) return "В имени есть недопустимые символы.";
        }

        var occupied = new bool[4];
        foreach (Player other in Players) {
            if (other.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
                return "Это имя уже занято.";
            occupied[other.Seat] = true;
        }

        // Место хранит прогресс героя. У нового подключения всегда новый Id.
        int seat = 0;
        while (occupied[seat])
            seat++;
        player = seats[seat];
        player.Id = nextId++;
        player.Name = name;
        Players.Insert(seat, player);
        return null;
    }

    public void Leave(int id) {
        Player? player = Player.Find(Players, id);
        if (player == null) return;
        ClearChoices();
        secrets[player.Seat] = "";
        Players.Remove(player);
        if (Players.Count == 0)
            Reset();
    }

    public string? PlacePoint(int id, float x, float y) {
        if (Result != "") return "Партия уже закончилась.";
        if (!float.IsFinite(x) || !float.IsFinite(y) || x < 0 || x > 1 || y < 0 || y > 1)
            return "Метка должна быть внутри поля.";
        if (Points.Count >= 256) return "На карте уже 256 меток.";

        Player? player = Player.Find(Players, id);
        if (player == null) return "Игрок не подключён.";
        Points.Add(new GamePoint { PlayerId = id, Color = player.Color, X = x, Y = y });
        return null;
    }

    public string Secret(int id) {
        Player? player = Player.Find(Players, id);
        if (player == null) return "";
        return secrets[player.Seat];
    }

    public string? Play(int id, GameMessage message) {
        if (Result != "") return "Партия уже закончилась.";
        if (Players.Count < GameMessage.MaxPlayers) return "Для игры нужны четыре участника.";
        if (message.Type == "Move" && message.QuestionId != 0) return Answer(id, message);
        if (Waiting) return "Дождитесь ответа на вопрос.";
        if (id != CurrentId) return "Сейчас ход другого игрока.";
        if (message.Type != "Move" || string.IsNullOrEmpty(message.Card))
            return "Выберите карту.";
        if (message.Boat < 0 || (message.Boat > 3 && message.Boat != 12 &&
            message.Boat != 13 && message.Boat != 23))
            return "Неизвестный вариант лодки.";

        Player actor = seats[turnSeat];
        if (message.Card == "End") {
            if (message.TargetId != 0 || message.SecondTargetId != 0)
                return "Для завершения хода цель не нужна.";
            if (!ActionPlayed && !(BonusPlayed && actor.NoAffordableAction(Rage, Speed)))
                return "Сначала сыграйте карту действия.";
            HuntEnd = 0;
            FinishTurn();
        } else {
            string? error = PlayCard(actor, message);
            if (Waiting) return null;
            ClearChoices();
            if (error != null) return error;
            // После действия разрешено сыграть бонус, в том числе только что полученный.
            if (actor.Out || (ActionPlayed && (BonusPlayed || hands[turnSeat].Count == 0)))
                FinishTurn();
        }
        foreach (Player player in Players)
            player.CardCount = hands[player.Seat].Count;
        return null;
    }

    private void FinishTurn() {
        if (Result != "") return;
        if (BoatSize > 0 && CountAt(GameMessage.Finish) == BoatSize) {
            var names = new List<string>();
            foreach (Player player in Players) {
                if (!player.Caught && player.Position == GameMessage.Finish)
                    names.Add(player.Name);
            }
            Result = "Спаслись: " + string.Join(", ", names);
            return;
        }

        // Только в конце хода. Заполненная лодка успевает уплыть до охоты.
        if (Rage == 9) {
            LastEvent += $" · Охота на {Speed}";
            bool caught = MoveDog(Speed);
            if (!caught) {
                Speed = Math.Min(8, Speed + 1);
                Rage = 3 + captured;
            }
        }
        if (Result != "") return;
        caughtThisTurn.Clear();
        ActionPlayed = false;
        BonusPlayed = false;
        do {
            turnSeat = (turnSeat + 1) % seats.Length;
        }
        while (seats[turnSeat].Out);
    }

    private int CountAt(int position) {
        int count = 0;
        foreach (Player hero in Players) {
            if (!hero.Caught && hero.Position == position)
                count++;
        }
        return count;
    }

    private bool CanEnter(int position) {
        if (position == 12 || position == 13)
            return CountAt(position) == 0; // На ступени только один герой.
        if (position == GameMessage.Finish) return CountAt(position) < BoatSize;
        return position >= 0 && position < GameMessage.Finish;
    }

    private void MoveHero(Player hero, int steps, int boat) {
        if (hero.Caught || Result != "") return;
        int start = hero.Position;
        for (int i = 0; i < Math.Abs(steps); i++) {
            int next = hero.Position + Math.Sign(steps);
            if (!CanEnter(next)) break;
            hero.Position = next;
            if (next == DogPosition) {
                Capture();
                return;
            }
            if (next == 16 && BoatSize == 0) {
                BoatSize = boats[0];
                Array.Fill(secrets, "");
                LastEvent += $" · Лодка на {BoatSize}";
                CheckDefeat();
                if (Result != "") return;
            }
        }

        // Символ клетки работает только при остановке.
        if (hero.Position == start) return;
        switch (hero.Position) {
            case 4:
                Draw(hero, 1);
                break;
            case 8:
                InspectBoat(hero, boat);
                break;
            case 18:
                Rage = Math.Min(9, Rage + 1);
                break;
        }
    }

    private void InspectBoat(Player player, int choice) {
        if (BoatSize != 0) return;
        if (choice <= 3) {
            int number = Math.Max(1, choice);
            secrets[player.Seat] = $"Лодка №{number} · мест: {boats[number - 1]}";
            return;
        }
        // Для обмена передаём номера двух лодок одним числом: 12, 13 или 23.
        int first = choice / 10 - 1;
        int second = choice % 10 - 1;
        int temp = boats[first];
        boats[first] = boats[second];
        boats[second] = temp;
        Array.Fill(secrets, "");
        LastEvent += $" · Обмен лодок {first + 1} и {second + 1}";
    }

    private bool MoveDog(int steps) {
        for (int i = 0; i < steps && DogPosition < 19; i++) {
            DogPosition++;
            HuntEnd = DogPosition;
            if (CountAt(DogPosition) > 0) {
                Capture();
                return true;
            }
        }
        return false;
    }

    private void Capture() {
        HuntEnd = DogPosition;
        foreach (Player hero in Players) {
            if (hero.Caught || hero.Position != DogPosition) continue;
            caughtThisTurn.Add(hero);
            hero.Caught = true;
            captured++;
            hero.Out = captured > 2 || hero.Position == 19;
            hero.Used.Clear();
            DiscardAllSupport(hero);
            LastEvent += " · Пойман: " + hero.Name;

            if (hero.Out) continue;
            if (hero.Position <= 2)
                Draw(hero, 2);
            else if (hero.Position <= 6)
                Draw(hero, 1);
        }

        // Возвращаем пса на ближайший знак строго позади места поимки.
        int[] checkpoints = { 0, 2, 5, 7, 9, 11, 14, 16 };
        int position = DogPosition;
        DogPosition = 0;
        foreach (int mark in checkpoints) {
            if (mark < position)
                DogPosition = mark;
        }
        Rage = 3 + captured;
        Speed = 3;
        CheckDefeat();
    }

    private void CheckDefeat() {
        if (captured < 4 && 4 - captured >= BoatSize) return;
        // За ход поймать могут несколько раз. Все жертвы последнего хода проигрывают.
        foreach (Player hero in caughtThisTurn) {
            hero.Out = true;
            hands[hero.Seat].Clear();
        }
        var winners = new List<string>();
        foreach (Player player in Players) {
            if (player.Caught && !player.Out)
                winners.Add(player.Name);
        }
        Result = "Победил Цербер";
        if (winners.Count > 0)
            Result += " · " + string.Join(", ", winners);
    }
}
