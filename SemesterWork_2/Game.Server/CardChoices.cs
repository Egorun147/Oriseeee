using Game.Shared;

namespace Game.Server;

// Игроки по очереди отвечают на вопросы. До последнего ответа игра не меняется.
public partial class GameState {
    private GameMessage? pending;
    private readonly List<string>[] payment = { new(), new(), new(), new() };
    private readonly string?[] defense = new string?[4];
    private readonly List<Player> helpers = new();
    private Player? helper;
    private Player? respondent;
    private int questionId;
    private string question = "";
    private List<string> options = new();
    private const string Retreat = "Отступить на 2";
    private const string Refuse = "Не помогать";

    public bool Waiting => pending != null;

    private void ClearChoices() {
        pending = null;
        helper = null;
        respondent = null;
        foreach (var list in payment) list.Clear();
        Array.Clear(defense);
    }

    private void Ask(GameMessage move, Player player, string text, List<string> buttons) {
        pending = move;
        respondent = player;
        question = text;
        options = buttons;
        questionId++;
    }

    public GameMessage QuestionFor(int id) {
        var message = new GameMessage {
            Type = "Choice", QuestionId = questionId, PlayerId = respondent!.Id,
            Text = "Отвечает " + respondent.Name
        };
        // Названия карт видит только владелец руки.
        if (id == respondent.Id) {
            message.Text = question;
            message.Options = options;
        }
        return message;
    }

    private string? Answer(int id, GameMessage reply) {
        if (pending == null || reply.QuestionId != questionId)
            return "Вопрос уже закрыт.";
        if (id == CurrentId && reply.Answer == -1) {
            ClearChoices();
            HuntEnd = 0;
            return null;
        }
        if (respondent == null || id != respondent.Id || reply.Answer < 1 || reply.Answer > options.Count)
            return "Недопустимый ответ.";

        string choice = options[reply.Answer - 1];
        if (respondent.Caught != seats[turnSeat].Caught) {
            defense[respondent.Seat] = choice;
        } else if (choice.StartsWith("Помощь: ", StringComparison.Ordinal)) {
            helper = helpers[reply.Answer - 1];
        } else {
            if (choice != Refuse) payment[respondent.Seat].Add(choice);
            helper = null;
        }

        // Продолжаем исходный ход. Из ответа не берём ни карту действия, ни цели.
        GameMessage move = pending;
        pending = null;
        return Play(CurrentId, move);
    }

    private List<string> Available(Player player, string card) {
        var left = new List<string>(hands[player.Seat]);
        if (player.Seat == turnSeat) left.Remove(card);
        foreach (string used in payment[player.Seat]) left.Remove(used);
        return left;
    }

    private bool ChoosePayment(Player actor, GameMessage move, int cost) {
        int need = cost;
        foreach (var list in payment) need -= list.Count;
        if (need == 0) return true;
        if (helper != null) {
            var cards = Available(helper, move.Card!);
            string title = move.Card!;
            if (title == "3") title = "Помощь";
            cards.Add(Refuse);
            Ask(move, helper, actor.Name + " просит сбросить карту за «" + title + "»", cards);
            return false;
        }

        helpers.Clear();
        var buttons = new List<string>();
        foreach (Player player in Players) {
            if (player == actor || player.Out || player.Caught != actor.Caught) continue;
            if (Available(player, move.Card!).Count == 0) continue;
            helpers.Add(player);
            buttons.Add("Помощь: " + player.Name);
        }
        var own = Available(actor, move.Card!);
        if (helpers.Count == 0 && own.Count == need) {
            payment[actor.Seat].AddRange(own);
            return true;
        }
        buttons.AddRange(own);
        Ask(move, actor, $"Выбери карту или попроси помощи. Осталось сбросить: {need}", buttons);
        return false;
    }

    private bool ChooseDefense(GameMessage move, List<Player> targets) {
        foreach (Player hero in targets) {
            if (defense[hero.Seat] != null) continue;
            var cards = new List<string>(hands[hero.Seat]);
            if (move.Strong) cards.Add(Retreat);
            if (cards.Count == 0) continue;
            if (cards.Count == 1) {
                defense[hero.Seat] = cards[0];
                continue;
            }
            string prompt = "Вредительство. Выбери карту для сброса";
            if (move.Strong) prompt += " или отступи на 2";
            Ask(move, hero, prompt, cards);
            return false;
        }
        return true;
    }
}
