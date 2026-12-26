using Game.Shared;
using Microsoft.VisualStudio.TestTools.UnitTesting;

[assembly: DoNotParallelize]

namespace Game.Server.UnitTests;

[TestClass]
public class GameStateTests {
    // В тестах первая лодка всегда одноместная.
    private readonly GameState game = new GameState(1);

    private Player AddPlayer(string name) {
        Assert.IsNull(game.Join(name, out Player? player));
        Assert.IsNotNull(player);
        return player;
    }

    [TestMethod]
    public void FirstPlayerGetsColor() {
        Player alex = AddPlayer("Alex");
        StringAssert.StartsWith(alex.Color, "#");
        Assert.AreEqual(7, alex.Color.Length);
    }

    [TestMethod]
    public void PlayersGetDifferentColors() {
        Player alex = AddPlayer("Alex");
        Player maria = AddPlayer("Maria");
        Assert.AreNotEqual(alex.Color, maria.Color);
    }

    [TestMethod]
    public void PointUsesPlayerColor() {
        Player alex = AddPlayer("Alex");
        Assert.IsNull(game.PlacePoint(alex.Id, 0.2f, 0.3f));
        Assert.AreEqual(alex.Color, game.Points[0].Color);
    }

    [TestMethod]
    public void PointBelongsToItsAuthor() {
        AddPlayer("Alex");
        Player maria = AddPlayer("Maria");
        Assert.IsNull(game.PlacePoint(maria.Id, 0.5f, 0.7f));
        Assert.AreEqual(maria.Id, game.Points[0].PlayerId);
    }

    [TestMethod]
    public void PointKeepsItsColorAndOwnerAfterExit() {
        Player alex = AddPlayer("Alex");
        AddPlayer("Maria");
        Assert.IsNull(game.PlacePoint(alex.Id, 0.2f, 0.3f));
        game.Leave(alex.Id);
        Assert.HasCount(1, game.Players);
        Assert.AreEqual(alex.Color, game.Points[0].Color);
        Assert.AreEqual(alex.Id, game.Points[0].PlayerId);
    }

    [TestMethod]
    public void AllPointsStayWhileSomeoneIsConnected() {
        Player alex = AddPlayer("Alex");
        Player maria = AddPlayer("Maria");
        AddPlayer("Ivan");
        Assert.IsNull(game.PlacePoint(alex.Id, 0.2f, 0.3f));
        Assert.IsNull(game.PlacePoint(maria.Id, 0.6f, 0.7f));
        game.Leave(alex.Id);
        game.Leave(maria.Id);
        Assert.HasCount(2, game.Points);
    }

    [TestMethod]
    public void LastExitClearsField() {
        Player alex = AddPlayer("Alex");
        Assert.IsNull(game.PlacePoint(alex.Id, 0.5f, 0.3f));
        game.Leave(alex.Id);
        Assert.IsEmpty(game.Points);
        Assert.IsEmpty(game.Players);
    }

    [TestMethod]
    public void NextSessionStartsWithCleanFieldAndFreeColors() {
        Player alex = AddPlayer("Alex");
        Assert.IsNull(game.PlacePoint(alex.Id, 0.2f, 0.3f));
        game.Leave(alex.Id);
        Player maria = AddPlayer("Maria");
        Assert.IsEmpty(game.Points);
        Assert.AreEqual(alex.Color, maria.Color);
        Assert.AreEqual(2, maria.Position);
        Assert.IsEmpty(game.Result);
    }

    [TestMethod]
    public void InvalidOrDuplicateNameDoesNotTakeASeat() {
        AddPlayer("Alex");
        Assert.IsNotNull(game.Join("  ", out _));
        Assert.IsNotNull(game.Join(" alex ", out _));
        Assert.IsNotNull(game.Join(new string('a', 17), out _));
        Assert.IsNotNull(game.Join("Ma\nria", out _));
        Assert.HasCount(1, game.Players);
    }

    [TestMethod]
    public void InvalidPointsAreRejected() {
        Player alex = AddPlayer("Alex");
        Assert.IsNotNull(game.PlacePoint(alex.Id, -0.1f, 0.2f));
        Assert.IsNotNull(game.PlacePoint(alex.Id, 0.5f, 1.1f));
        Assert.IsNotNull(game.PlacePoint(alex.Id, float.NaN, 0.2f));
        Assert.IsNotNull(game.PlacePoint(alex.Id + 10, 0.2f, 0.2f));
        Assert.IsEmpty(game.Points);
    }

    private Player StartGame() {
        Player alex = AddPlayer("Alex");
        AddPlayer("Maria");
        AddPlayer("Ivan");
        AddPlayer("Oleg");
        return alex;
    }

    private static GameMessage Move(string card, bool strong = false, int target = 0, int second = 0) {
        return new GameMessage { Type = "Move", Card = card, Strong = strong,
            TargetId = target, SecondTargetId = second };
    }

    // Если после действия можно разыграть бонус, отказываемся от него.
    private void PlayWithoutBonus(string card) {
        int id = game.CurrentId;
        Assert.IsNull(game.Play(id, Move(card)));
        if (game.CurrentId == id && game.ActionPlayed)
            Assert.IsNull(game.Play(id, Move("End")));
    }

    [TestMethod]
    public void OnlyCurrentPlayerCanUseAnActionAfterFourJoins() {
        Player alex = AddPlayer("Alex");
        Assert.IsNotNull(game.Play(alex.Id, Move("1")));
        Player maria = AddPlayer("Maria");
        AddPlayer("Ivan");
        AddPlayer("Oleg");
        Assert.IsNotNull(game.Play(maria.Id, Move("1")));
        Assert.IsNotNull(game.Play(alex.Id, Move("End")));
        Assert.IsNotNull(game.Play(alex.Id, Move("5")));
        Assert.IsNull(game.Play(alex.Id, Move("1")));
        Assert.HasCount(2, game.Hand(alex.Id));
        Assert.IsEmpty(game.Hand(maria.Id));
        Assert.IsNotNull(game.Play(alex.Id, Move("2")));
        Assert.IsNull(game.Play(alex.Id, Move("End")));
        Assert.AreEqual(maria.Id, game.CurrentId);
    }

    [TestMethod]
    public void PlayedActionNeedsRecharge() {
        Player alex = StartGame();
        PlayWithoutBonus("2");
        Assert.AreEqual(4, alex.Position);
        Assert.HasCount(1, game.Hand(alex.Id));
        for (int i = 0; i < 3; i++)
            PlayWithoutBonus("4");
        Assert.IsNotNull(game.Play(alex.Id, Move("2")));
        PlayWithoutBonus("4");
        Assert.IsEmpty(alex.Used);
    }

    [TestMethod]
    public void StrongActionNeedsPaymentAndValidTarget() {
        Player alex = StartGame();
        Player maria = game.Players[1];
        Assert.IsNotNull(game.Play(alex.Id, Move("3", true, maria.Id)));
        Assert.IsEmpty(alex.Used);
        // Подготавливаем нужную карту, чтобы тест не зависел от перемешивания.
        game.Hand(alex.Id).Add("Эгоизм");
        Assert.IsNotNull(game.Play(alex.Id, Move("3", true, alex.Id)));
        Assert.HasCount(1, game.Hand(alex.Id));
        Assert.IsNull(game.Play(alex.Id, Move("3", true, maria.Id)));
        Assert.IsEmpty(game.Hand(alex.Id));
        Assert.AreEqual(3, alex.Position);
        Assert.AreEqual(4, maria.Position);
    }

    [TestMethod]
    public void EscapeUsesTwoDifferentHeroesInChosenOrder() {
        Player alex = StartGame();
        Player ivan = game.Players[2];
        Player oleg = game.Players[3];
        Assert.IsNotNull(game.Play(alex.Id, Move("2", true, oleg.Id)));
        Assert.IsNotNull(game.Play(alex.Id, Move("2", true, oleg.Id, oleg.Id)));
        Assert.IsNotNull(game.Play(alex.Id, Move("2", true, oleg.Id, alex.Id)));
        Assert.IsNotNull(game.Play(alex.Id, Move("2", false, ivan.Id)));
        Assert.IsEmpty(alex.Used);
        Assert.AreEqual(3, game.Rage);
        Assert.AreEqual(2, oleg.Position);

        GameMessage move = Move("2", true, oleg.Id, ivan.Id);
        Assert.IsNull(game.Play(alex.Id, GameMessage.FromJson(move.ToJson())));
        Assert.AreEqual(5, oleg.Position);
        Assert.AreEqual(3, ivan.Position);
        Assert.AreEqual(2, game.Players[1].Position);
    }

    [TestMethod]
    public void SacrificeMovesOnlyChosenHeroBack() {
        Player alex = StartGame();
        Player oleg = game.Players[3];
        game.Hand(alex.Id).Add("Жертва");
        Assert.IsNotNull(game.Play(alex.Id, Move("Жертва")));
        Assert.HasCount(1, game.Hand(alex.Id));
        Assert.IsNull(game.Play(alex.Id, Move("Жертва", false, oleg.Id)));
        Assert.AreEqual(1, oleg.Position);
        Assert.AreEqual(2, game.Players[1].Position);
    }

    [TestMethod]
    public void HeroCanChooseDirectionForStrongBonus() {
        Player alex = StartGame();
        Player ivan = game.Players[2];
        ivan.Position = 6;
        game.Hand(alex.Id).Add("Беспринципность");
        game.Hand(alex.Id).Add("Эгоизм");
        GameMessage move = Move("Беспринципность", true, ivan.Id);
        move.Back = true;
        Assert.IsNull(game.Play(alex.Id, move));
        Assert.AreEqual(4, ivan.Position);
        Assert.AreEqual(3, alex.Position);
    }

    private Player StartDogTurn() {
        StartGame();
        PlayWithoutBonus("2");
        PlayWithoutBonus("2");
        for (int i = 0; i < 4; i++)
            PlayWithoutBonus("4");
        Player ivan = game.Players[2];
        Assert.IsTrue(ivan.Caught);
        Assert.AreEqual(ivan.Id, game.CurrentId);
        return ivan;
    }

    [TestMethod]
    public void PursuitAdvancesChosenHeroAndPushesOthersBack() {
        Player ivan = StartDogTurn();
        Player maria = game.Players[1];
        Assert.IsNotNull(game.Play(ivan.Id, Move("2", false, game.Players[3].Id)));
        Assert.IsNull(game.Play(ivan.Id, Move("2", false, maria.Id)));
        Assert.AreEqual(5, maria.Position);
        Assert.AreEqual(3, game.Players[0].Position);
    }

    [TestMethod]
    public void TrickUsesSeparateTargetsForPriceAndPush() {
        Player ivan = StartDogTurn();
        Player alex = game.Players[0];
        Player maria = game.Players[1];
        game.Hand(ivan.Id).Add("Уловка");
        Assert.IsNotNull(game.Play(ivan.Id, Move("Уловка", true, alex.Id, alex.Id)));
        Assert.AreEqual(4, alex.Position);
        Assert.IsNull(game.Play(ivan.Id, Move("Уловка", true, maria.Id, alex.Id)));
        Assert.AreEqual(5, maria.Position);
        Assert.AreEqual(1, alex.Position);
    }

    [TestMethod]
    public void MassEffectNeedsNoTarget() {
        Player ivan = StartDogTurn();
        game.Hand(ivan.Id).Add("Вероломство");
        Assert.IsNull(game.Play(ivan.Id, Move("Вероломство", true)));
        // Второй союзник тоже может заплатить. В этом тесте Иван платит сам.
        for (int i = 0; i < 2; i++) {
            var question = game.QuestionFor(ivan.Id);
            Assert.IsNull(game.Play(ivan.Id, Reply(question, question.Options!.Count)));
        }
        Assert.IsFalse(game.Waiting);
        Assert.AreEqual(2, game.Players[0].Position);
        Assert.AreEqual(2, game.Players[1].Position);
    }

    [TestMethod]
    public void OnlyOneBonusPerTurnAndOnlyFromHand() {
        Player alex = StartGame();
        Assert.IsNotNull(game.Play(alex.Id, Move("Эгоизм")));
        game.Hand(alex.Id).Add("Эгоизм");
        game.Hand(alex.Id).Add("Эгоизм");
        Assert.IsNull(game.Play(alex.Id, Move("Эгоизм")));
        Assert.AreEqual(3, alex.Position);
        Assert.IsTrue(game.BonusPlayed);
        Assert.AreEqual(alex.Id, game.CurrentId);
        Assert.IsNotNull(game.Play(alex.Id, Move("Эгоизм")));
        Assert.HasCount(1, game.Hand(alex.Id));
    }

    [TestMethod]
    public void BoatIsSecretUntilFinalSection() {
        Player alex = StartGame();
        GameMessage peek = Move("4", true);
        peek.Boat = 1;
        Assert.IsNull(game.Play(alex.Id, peek));
        Assert.IsFalse(string.IsNullOrEmpty(game.Secret(alex.Id)));
        Assert.IsTrue(string.IsNullOrEmpty(game.Secret(game.Players[1].Id)));
        Assert.AreEqual(0, game.BoatSize);
    }

    [TestMethod]
    public void ReplacementTakesOverSeatAndHand() {
        Player alex = StartGame();
        PlayWithoutBonus("2");
        int next = game.CurrentId;
        int oldId = alex.Id;
        int oldSeat = alex.Seat;
        game.Leave(oldId);
        Assert.AreEqual(0, game.CurrentId);
        Player replacement = AddPlayer("Dima");
        Assert.AreNotEqual(oldId, replacement.Id);
        Assert.AreEqual(oldSeat, replacement.Seat);
        Assert.AreEqual(4, replacement.Position);
        Assert.HasCount(1, game.Hand(replacement.Id));
        Assert.AreEqual(next, game.CurrentId);
    }

    [TestMethod]
    public void FullBoatEndsGame() {
        Player alex = StartGame();
        // Алекс открывает лодку. Каждый из трёх товарищей двигает его ещё на шаг.
        alex.Position = 15;
        PlayWithoutBonus("2");
        Assert.AreEqual(1, game.BoatSize);
        Assert.IsEmpty(game.Result);
        for (int i = 1; i <= 3; i++) {
            int id = game.Players[i].Id;
            Assert.IsNull(game.Play(id, Move("3", false, alex.Id)));
            if (game.CurrentId == id)
                Assert.IsNull(game.Play(id, Move("End")));
        }
        Assert.AreEqual(GameMessage.Finish, alex.Position);
        StringAssert.Contains(game.Result, alex.Name);
        Assert.AreEqual(0, game.CurrentId);
        Assert.IsNotNull(game.Play(game.Players[1].Id, Move("1")));
    }

    [TestMethod]
    public void FirstTwoCaughtPlayersSwitchTeamsAndThirdIsOut() {
        Player alex = StartGame();
        PlayWithoutBonus("2");
        for (int turn = 0; turn < 5; turn++)
            PlayWithoutBonus("4");
        Assert.IsFalse(alex.Caught);
        Assert.IsEmpty(game.Result);
        for (int i = 1; i <= 2; i++) {
            Player ally = game.Players[i];
            Assert.IsTrue(ally.Caught);
            Assert.IsFalse(ally.Out);
            Assert.HasCount(2, game.Hand(ally.Id));
        }
        Assert.IsTrue(game.Players[3].Out);
        Assert.AreEqual(game.Players[2].Id, game.CurrentId);
        int rage = game.Rage;
        Assert.IsNull(game.Play(game.CurrentId, Move("2", true)));
        Assert.AreEqual(rage + 1, game.Rage);
        Assert.IsNull(game.Play(game.CurrentId, Move("End")));
        Assert.AreEqual(alex.Id, game.CurrentId);
    }

    [TestMethod]
    public void FirstHuntCatchesEveryoneWhoStayedAtTheGate() {
        StartGame();
        for (int turn = 0; turn < 5; turn++)
            PlayWithoutBonus("4");
        Assert.IsEmpty(game.Result);
        PlayWithoutBonus("4");
        StringAssert.Contains(game.Result, "Цербер");
        Assert.AreEqual(0, game.CurrentId);
    }

    private static GameMessage Reply(GameMessage question, int number) {
        return new GameMessage { Type = "Move", QuestionId = question.QuestionId, Answer = number };
    }

    [TestMethod]
    public void HelperMustAgreeBeforePaying() {
        Player alex = StartGame();
        Player helper = game.Players[1];
        game.Hand(helper.Id).Add("Эгоизм");
        Assert.IsNull(game.Play(alex.Id, Move("3", true, helper.Id)));
        var ask = game.QuestionFor(alex.Id);
        Assert.IsNull(game.Play(alex.Id, Reply(ask, 1)));
        var offer = game.QuestionFor(helper.Id);
        Assert.IsNull(game.QuestionFor(alex.Id).Options);
        Assert.IsNotNull(game.Play(alex.Id, Reply(offer, 1)));
        Assert.IsNotNull(game.Play(helper.Id, Reply(ask, 1)));
        Assert.IsNotNull(game.Play(helper.Id, Reply(offer, 999)));
        Assert.IsNull(game.Play(helper.Id, Reply(offer, 2))); // отказ
        Assert.HasCount(1, game.Hand(helper.Id));
        Assert.AreEqual(2, alex.Position);
        Assert.IsNull(game.Play(alex.Id, Reply(game.QuestionFor(alex.Id), 1)));
        Assert.IsNull(game.Play(helper.Id, Reply(game.QuestionFor(helper.Id), 1)));
        Assert.IsFalse(game.Waiting);
        Assert.AreEqual(3, alex.Position);
        Assert.AreEqual(4, helper.Position);
        Assert.HasCount(1, game.Hand(helper.Id)); // на клетке 4 получил новую карту
    }

    [TestMethod]
    public void CancellationAndDisconnectKeepBothHands() {
        Player alex = StartGame();
        Player helper = game.Players[1];
        game.Hand(alex.Id).AddRange(["Фаворитизм", "Жертва", "Эгоизм"]);
        game.Hand(helper.Id).Add("Отчаяние");
        var move = Move("Фаворитизм", true, helper.Id, game.Players[2].Id);
        Assert.IsNull(game.Play(alex.Id, move));
        Assert.IsNull(game.Play(alex.Id, Reply(game.QuestionFor(alex.Id), 2)));
        Assert.IsNull(game.Play(alex.Id, Reply(game.QuestionFor(alex.Id), -1)));
        Assert.IsFalse(game.Waiting);
        Assert.IsNull(game.Play(alex.Id, move));
        Assert.IsNull(game.Play(alex.Id, Reply(game.QuestionFor(alex.Id), 1)));
        var old = game.QuestionFor(helper.Id);
        game.Leave(helper.Id);
        Player next = AddPlayer("New");
        Assert.IsFalse(game.Waiting);
        Assert.IsNotNull(game.Play(next.Id, Reply(old, 1)));
        Assert.HasCount(3, game.Hand(alex.Id));
        Assert.HasCount(1, game.Hand(next.Id));
        Assert.IsFalse(game.BonusPlayed);
    }

    [TestMethod]
    public void SabotageLetsEachHeroChooseSeparately() {
        Player dog = StartDogTurn();
        Player first = game.Players[0];
        Player second = game.Players[1];
        game.Hand(dog.Id).Clear();
        game.Hand(dog.Id).AddRange(["Вредительство", "Засада"]);
        game.Hand(game.Players[3].Id).Clear();
        // Стартовая охота оставила случайные бонусы. Задаём проверяемые руки явно.
        game.Hand(first.Id).Clear();
        game.Hand(first.Id).Add("Жертва");
        game.Hand(second.Id).Clear();
        game.Hand(second.Id).AddRange(["Фаворитизм", "Эгоизм"]);
        Assert.IsNull(game.Play(dog.Id, Move("Вредительство", true)));
        var question = game.QuestionFor(first.Id);
        Assert.AreEqual(first.Id, question.PlayerId);
        Assert.IsNull(game.Play(first.Id, Reply(question, question.Options!.Count)));
        Assert.AreEqual(4, first.Position);
        Assert.IsNull(game.Play(second.Id, Reply(game.QuestionFor(second.Id), 2)));
        Assert.IsFalse(game.Waiting);
        Assert.AreEqual(2, first.Position);
        Assert.HasCount(1, game.Hand(first.Id));
        Assert.AreEqual(4, second.Position);
        Assert.HasCount(1, game.Hand(second.Id));
        Assert.AreEqual("Фаворитизм", game.Hand(second.Id)[0]);
        Assert.IsEmpty(game.Hand(dog.Id));
    }

    [TestMethod]
    public void FavoritismCanSplitThePriceWithoutPayingWithItself() {
        Player alex = StartGame();
        Player maria = game.Players[1];
        Player ivan = game.Players[2];
        game.Hand(alex.Id).AddRange(["Фаворитизм", "Эгоизм"]);
        game.Hand(maria.Id).AddRange(["Жертва", "Малодушие"]);
        game.Hand(ivan.Id).Add("Отчаяние");
        Assert.IsNull(game.Play(alex.Id, Move("Фаворитизм", true, maria.Id, ivan.Id)));
        Assert.DoesNotContain("Фаворитизм", game.QuestionFor(alex.Id).Options!);
        Assert.IsNull(game.Play(alex.Id, Reply(game.QuestionFor(alex.Id), 1)));
        Assert.IsNull(game.Play(maria.Id, Reply(game.QuestionFor(maria.Id), 2)));
        Assert.IsNull(game.Play(alex.Id, Reply(game.QuestionFor(alex.Id), 2)));
        Assert.IsNull(game.Play(ivan.Id, Reply(game.QuestionFor(ivan.Id), 1)));
        Assert.IsNull(game.Play(alex.Id, Reply(game.QuestionFor(alex.Id), 2)));
        Assert.IsFalse(game.Waiting);
        Assert.AreEqual(5, alex.Position);
        Assert.AreEqual(4, maria.Position);
        Assert.AreEqual(3, ivan.Position);
        Assert.IsEmpty(game.Hand(alex.Id));
        Assert.IsEmpty(game.Hand(ivan.Id));
        Assert.AreEqual("Жертва", game.Hand(maria.Id)[0]);
    }

    [TestMethod]
    public void FullRageDoesNotGiveFreeRecharge() {
        StartGame();
        for (int i = 0; i < 5; i++) PlayWithoutBonus("4");
        Player hero = game.Players[1];
        hero.Position = 17;
        game.Hand(hero.Id).Add("Эгоизм");
        Assert.IsNull(game.Play(hero.Id, Move("Эгоизм")));
        Assert.AreEqual(9, game.Rage);
        Assert.IsNotNull(game.Play(hero.Id, Move("4")));
        Assert.IsNotNull(game.Play(hero.Id, Move("End")));
        hero.Used.Add(3);
        Assert.IsNotNull(game.Play(hero.Id, Move("4", true)));
        Assert.IsNull(game.Play(hero.Id, Move("End")));
        Assert.Contains(3, hero.Used);
        Assert.AreNotEqual(hero.Id, game.CurrentId);
    }
}
