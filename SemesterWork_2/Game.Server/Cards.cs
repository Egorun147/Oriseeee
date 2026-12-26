using Game.Shared;

namespace Game.Server;

// Вторая часть GameState: колоды, стоимость и эффекты карт (стр. 7–8 правил).
public partial class GameState {
    private readonly List<string>[] hands = {
        new List<string>(), new List<string>(), new List<string>(), new List<string>()
    };
    private readonly List<string> support = new List<string>();
    private readonly List<string> tricks = new List<string>();
    private readonly List<string> spentSupport = new List<string>();
    private readonly List<string> spentTricks = new List<string>();

    private void PrepareDecks() {
        support.Clear();
        tricks.Clear();
        spentSupport.Clear();
        spentTricks.Clear();
        string[] gold = { "Жертва", "Беспринципность", "Фаворитизм", "Отчаяние",
                          "Эгоизм", "Малодушие", "Высокомерие" };
        string[] dark = { "Засада", "Предательство", "Расправа", "Вредительство",
                          "Вероломство", "Уловка" };
        for (int i = 0; i < 4; i++)
            support.AddRange(gold);
        for (int i = 0; i < 3; i++)
            tricks.AddRange(dark);
    }

    public List<string> Hand(int id) {
        Player? player = Player.Find(Players, id);
        if (player == null) return new List<string>();
        return hands[player.Seat];
    }

    private void Draw(Player player, int count) {
        List<string> deck = support;
        List<string> discard = spentSupport;
        if (player.Caught) {
            deck = tricks;
            discard = spentTricks;
        }
        for (int i = 0; i < count; i++) {
            if (deck.Count == 0) {
                deck.AddRange(discard);
                discard.Clear();
                if (deck.Count == 0) return;
            }
            // Выбор случайной карты без возвращения заменяет перемешивание.
            int index = Random.Shared.Next(deck.Count);
            hands[player.Seat].Add(deck[index]);
            deck.RemoveAt(index);
        }
    }

    private void DiscardAllSupport(Player hero) {
        spentSupport.AddRange(hands[hero.Seat]);
        hands[hero.Seat].Clear();
    }

    private void Discard(Player player, int index) {
        List<string> hand = hands[player.Seat];
        if (player.Caught)
            spentTricks.Add(hand[index]);
        else
            spentSupport.Add(hand[index]);
        hand.RemoveAt(index);
    }

    private string? CheckTargets(Player actor, GameMessage move, List<Player> targets) {
        List<TargetChoice> choices = TargetChoice.ForMove(actor, move);
        int[] ids = { move.TargetId, move.SecondTargetId };
        for (int i = 0; i < ids.Length; i++) {
            if (i >= choices.Count) {
                if (ids[i] != 0) return "Для этого эффекта указана лишняя цель.";
                continue;
            }

            int previous = 0;
            if (i == 1)
                previous = ids[0];
            List<Player> candidates = choices[i].Candidates(Players, actor, previous);
            // Если других героев не осталось, выполняем доступную часть эффекта.
            if (candidates.Count == 0 && ids[i] == 0) continue;
            Player? chosen = Player.Find(candidates, ids[i]);
            if (chosen == null)
                return "Выберите другого героя для эффекта «" + choices[i].Effect + "».";
            targets.Add(chosen);
        }

        // В «Преследовании» выбранный герой платит движением, остальные отступают.
        bool pursuit = actor.Caught && move.Card == "2" && !move.Strong;
        bool allHeroes = move.Strong && (move.Card == "Вероломство" ||
            move.Card == "Вредительство" || move.Card == "Малодушие");
        if (pursuit || allHeroes) {
            foreach (Player hero in Players) {
                if (hero != actor && !hero.Caught && !hero.Out && hero.Id != move.TargetId)
                    targets.Add(hero);
            }
        }
        return null;
    }

    private string? PlayCard(Player actor, GameMessage message) {
        string card = message.Card!;
        bool strong = message.Strong;
        var others = new List<Player>();
        List<string> hand = hands[turnSeat];
        bool action = card is "1" or "2" or "3" or "4";
        int cost = 0;
        int forwardPrice = 0;

        // Сначала проверяем ВСЮ цену. Неудачный запрос не меняет ни колоду, ни поле.
        if (action) {
            if (ActionPlayed) return "Действие уже сыграно. Сыграйте бонус или завершите ход.";
            if (actor.Used.Contains(int.Parse(card))) return "Сначала верните действия картой 4.";
            if (!actor.Caught) {
                if (card == "3" && !strong && Speed == 8)
                    return "Нельзя поднять скорость выше 8.";
                if (card == "3" && strong)
                    cost = 1;
                if (card != "3" && Rage == 9)
                    return "Шкала заполнена. Нужна «Помощь». Если она недоступна, завершите ход.";
            } else {
                if (card == "1" && strong && Speed == 3)
                    return "Нельзя уменьшить скорость ниже 3.";
                if (card == "2" && !strong)
                    forwardPrice = 1;
                if (card == "4" && strong)
                    forwardPrice = 2;
            }
        } else {
            if (BonusPlayed || !hand.Contains(card)) return "Эту бонусную карту нельзя сыграть.";
            if (strong) {
                switch (card) {
                    case "Фаворитизм": cost = 3; break;
                    case "Расправа":
                    case "Вероломство": cost = 2; break;
                    case "Уловка": forwardPrice = 1; break;
                    case "Отчаяние":
                        if (!CanEnter(actor.Position - 1)) return "Нельзя отступить на клетку.";
                        break;
                    default: cost = 1; break;
                }
            }
        }

        int required = cost;
        if (!action)
            required++; // Сама сыгранная карта не может оплатить свой эффект.
        int available = hand.Count;
        foreach (Player ally in Players) {
            if (ally != actor && !ally.Out && ally.Caught == actor.Caught)
                available += hands[ally.Seat].Count;
        }
        if (available < required) return $"Нужно сбросить ещё карт: {required - available}.";
        string? targetError = CheckTargets(actor, message, others);
        if (targetError != null) return targetError;
        if (forwardPrice != 0) {
            if (message.TargetId == 0 || others[0].Position + forwardPrice > GameMessage.Finish)
                return "Выберите героя, который может продвинуться.";
            for (int i = 1; i <= forwardPrice; i++) {
                if (!CanEnter(others[0].Position + i)) return "Герою мешает занятая клетка.";
            }
        }

        if (!ChoosePayment(actor, message, cost)) return null;
        if (card == "Вредительство" && !ChooseDefense(message, others)) return null;

        HuntEnd = 0;
        string title = card;
        if (action) {
            string[] titles = { "Поддержка", "Побег", "Помощь", "Возврат" };
            if (actor.Caught)
                titles = new string[] { "Разгон", "Преследование", "Натиск", "Возврат" };
            int number = int.Parse(card);
            title = titles[number - 1];
            ActionPlayed = true;
            actor.Used.Add(number);
        } else {
            BonusPlayed = true;
            Discard(actor, hand.IndexOf(card));
        }
        LastEvent = actor.Name + " · " + title;
        if (strong)
            LastEvent += " (нижний эффект)";
        else
            LastEvent += " (верхний эффект)";
        foreach (Player payer in Players) {
            foreach (string paid in payment[payer.Seat])
                Discard(payer, hands[payer.Seat].IndexOf(paid));
        }

        if (forwardPrice > 0) {
            MoveHero(others[0], forwardPrice, message.Boat);
            others.RemoveAt(0); // Заплативший движением герой не может стать второй целью.
        }
        if (Result != "") return null;

        if (action && actor.Caught)
            DogAction(actor, others, message);
        else if (action)
            HeroAction(actor, others, message);
        else if (actor.Caught)
            TrickCard(actor, others, message);
        else
            SupportCard(actor, others, message);
        return null;
    }

    private void MoveOthers(List<Player> others, int boat, params int[] distances) {
        int index = 0;
        foreach (Player hero in others) {
            if (index >= distances.Length) break;
            if (distances[index] > 0 && hero.Position == GameMessage.Finish) continue;
            MoveHero(hero, distances[index], boat);
            index++;
        }
    }

    private void HeroAction(Player player, List<Player> others, GameMessage message) {
        if (message.Card != "3")
            Rage = Math.Min(9, Rage + 1);
        switch (message.Card) {
            case "1":
                if (message.Strong) {
                    Draw(player, 1);
                    for (int i = 0; i < 2 && i < others.Count; i++)
                        Draw(others[i], 1);
                } else
                    Draw(player, 2);
                break;
            case "2":
                if (message.Strong)
                    MoveOthers(others, message.Boat, 3, 1);
                else
                    MoveHero(player, 2, message.Boat);
                break;
            case "3":
                if (message.Strong) {
                    MoveHero(player, 1, message.Boat);
                    MoveOthers(others, message.Boat, 2);
                } else {
                    Speed++;
                    MoveHero(player, 2, message.Boat);
                    MoveOthers(others, message.Boat, 1);
                }
                break;
            case "4":
                player.Used.Clear();
                if (message.Strong)
                    InspectBoat(player, message.Boat);
                else
                    Draw(player, 1);
                break;
        }
    }

    private void DogAction(Player player, List<Player> others, GameMessage message) {
        switch (message.Card) {
            case "1":
                if (message.Strong) {
                    Speed--;
                    Draw(player, 2);
                    foreach (Player ally in Players) {
                        if (ally.Caught && !ally.Out && ally != player)
                            Draw(ally, 1);
                    }
                } else
                    Speed = Math.Min(8, Speed + 1);
                break;
            case "2":
                if (message.Strong)
                    Rage = Math.Min(9, Rage + 1);
                else
                    MoveOthers(others, message.Boat, -1, -1, -1);
                break;
            case "3":
                if (message.Strong)
                    Draw(player, 1);
                else
                    MoveDog(1);
                break;
            case "4":
                player.Used.Clear();
                if (message.Strong)
                    Draw(player, 1);
                break;
        }
    }

    private void SupportCard(Player player, List<Player> others, GameMessage message) {
        int value = 1;
        if (message.Strong)
            value = 2;
        int boat = message.Boat;
        switch (message.Card) {
            case "Жертва":
                Rage = Math.Max(3 + captured, Rage - value);
                MoveOthers(others, boat, -value);
                break;
            case "Беспринципность":
                MoveHero(player, 1, boat);
                if (message.Strong && !message.Back)
                    MoveOthers(others, boat, 2);
                else
                    MoveOthers(others, boat, -value);
                break;
            case "Фаворитизм":
                if (message.Strong) {
                    MoveHero(player, 3, boat);
                    MoveOthers(others, boat, 2, 1);
                } else {
                    MoveHero(player, 1, boat);
                    MoveOthers(others, boat, 1);
                }
                break;
            case "Отчаяние":
                if (message.Strong) {
                    MoveHero(player, -1, boat);
                    MoveOthers(others, boat, 3);
                } else
                    MoveHero(player, -2, boat);
                break;
            case "Эгоизм":
                MoveHero(player, value, boat);
                break;
            case "Малодушие":
                if (message.Strong) {
                    int ahead = 0;
                    foreach (Player hero in others) {
                        if (hero.Position > player.Position)
                            ahead++;
                    }
                    MoveHero(player, ahead, boat);
                } else
                    InspectBoat(player, boat);
                break;
            case "Высокомерие":
                if (message.Strong) {
                    MoveOthers(others, boat, 3);
                    Rage = Math.Max(3 + captured, Rage - 1);
                } else
                    MoveOthers(others, boat, 1, 1);
                break;
        }
    }

    private void TrickCard(Player player, List<Player> others, GameMessage message) {
        switch (message.Card) {
            case "Засада":
                if (message.Strong)
                    MoveDog(2);
                else
                    MoveDog(1);
                break;
            case "Предательство":
                if (message.Strong)
                    Rage = Math.Min(9, Rage + 2);
                else
                    Speed = Math.Min(8, Speed + 1);
                break;
            case "Расправа":
                if (message.Strong)
                    Speed = Math.Min(8, Speed + 2);
                else
                    Rage = Math.Min(9, Rage + 1);
                break;
            case "Вредительство":
                foreach (Player hero in others) {
                    string? choice = defense[hero.Seat];
                    if (choice == Retreat)
                        MoveHero(hero, -2, message.Boat);
                    else if (choice != null)
                        Discard(hero, hands[hero.Seat].IndexOf(choice));
                }
                break;
            case "Вероломство":
                if (message.Strong)
                    MoveOthers(others, message.Boat, -2, -2, -2);
                else
                    MoveOthers(others, message.Boat, -2);
                break;
            case "Уловка":
                if (message.Strong)
                    MoveOthers(others, message.Boat, -3);
                else
                    InspectBoat(player, message.Boat);
                break;
        }
    }
}
