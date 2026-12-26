namespace Game.Shared;

// Клиент показывает выбор, а сервер по тем же правилам проверяет оба номера.
public class TargetChoice {
    public string Effect { get; }
    private readonly bool forward;

    private TargetChoice(string effect, bool forward = false) {
        Effect = effect;
        this.forward = forward;
    }

    public List<Player> Candidates(List<Player> players, Player actor, int alreadyChosen, bool allowBack = false) {
        var result = new List<Player>();
        foreach (Player player in players) {
            if (player.Id == actor.Id || player.Id == alreadyChosen || player.Caught || player.Out)
                continue;
            if (forward && !allowBack && player.Position == GameMessage.Finish) continue;
            result.Add(player);
        }
        return result;
    }

    // Порядок важен. Например, у «Побега» первый герой получит +3, второй +1.
    public static List<TargetChoice> ForMove(Player actor, GameMessage move) {
        var one = new TargetChoice("+1 клетка", true);
        var two = new TargetChoice("+2 клетки", true);
        var three = new TargetChoice("+3 клетки", true);
        var backOne = new TargetChoice("−1 клетка");
        var backTwo = new TargetChoice("−2 клетки");

        // В квадратных скобках перечислены цели в порядке выбора. [] означает, что выбирать некого.
        if (actor.Caught) {
            switch (move.Card) {
                case "2" when !move.Strong: return [new TargetChoice("+1 клетка, остальным −1", true)];
                case "4" when move.Strong: return [two];
                case "Вредительство" when !move.Strong:
                    return [new TargetChoice("Сбросить карту"), new TargetChoice("Сбросить карту")];
                case "Вероломство" when !move.Strong: return [backTwo];
                case "Уловка" when move.Strong: return [one, new TargetChoice("−3 клетки")];
                default: return [];
            }
        }

        switch (move.Card) {
            case "1" when move.Strong:
                return [new TargetChoice("Взять карту"), new TargetChoice("Взять карту")];
            case "2" when move.Strong: return [three, one];
            case "3":
                if (move.Strong) return [two];
                return [one];
            case "Жертва":
            case "Беспринципность":
                if (!move.Strong) return [backOne];
                if (move.Card == "Беспринципность" && !move.Back) return [two];
                return [backTwo];
            case "Фаворитизм":
                if (move.Strong) return [two, one];
                return [one];
            case "Отчаяние" when move.Strong: return [three];
            case "Высокомерие":
                if (move.Strong) return [three];
                return [one, one];
            default: return [];
        }
    }
}
