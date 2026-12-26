using System.Threading.Channels;
using System.Security.Authentication;
using Game.Client;
using Game.Shared;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Game.Server.UnitTests;

[TestClass]
public class NetworkTests {
    private const int Port = 18912;
    private readonly string certificate = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".cer");
    private readonly List<TcpGameClient> clients = new List<TcpGameClient>();
    private readonly Dictionary<int, TcpGameClient> players = new Dictionary<int, TcpGameClient>();
    private readonly Dictionary<TcpGameClient, Channel<GameMessage>> inbox = new();
    private readonly List<Task> readers = new List<Task>();

    // У каждого клиента своя очередь. Даже если ответ пришёл сразу, тест его прочитает.
    private async Task<TcpGameClient> ConnectAsync(string name) {
        var client = new TcpGameClient(Port, certificate);
        clients.Add(client);
        var queue = Channel.CreateUnbounded<GameMessage>();
        inbox.Add(client, queue);
        client.MessageReceived += message => queue.Writer.WriteAsync(message).AsTask();
        await client.ConnectAsync(name).WaitAsync(TimeSpan.FromSeconds(10));
        readers.Add(client.ReceiveAsync());
        return client;
    }

    private async Task<GameMessage> ExpectAsync(TcpGameClient client, string type) {
        GameMessage message = await inbox[client].Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5));
        Assert.AreEqual(type, message.Type, message.Text);
        return message;
    }

    private async Task<GameMessage> JoinAsync(string name) {
        TcpGameClient client = await ConnectAsync(name);
        GameMessage joined = await ExpectAsync(client, "Players");
        foreach (TcpGameClient other in players.Values) {
            GameMessage update = await ExpectAsync(other, "Players");
            Assert.HasCount(players.Count + 1, update.Players!);
        }
        players.Add(joined.PlayerId, client);
        GameMessage state = await ExpectAsync(client, "GameState");
        Assert.HasCount(players.Count, state.Players!);
        return state;
    }

    // Проверяем одинаковый результат у всех, включая отправителя.
    private async Task<GameMessage> ExpectBroadcastAsync(string type, int peekId = 0) {
        GameMessage? first = null;
        foreach (int id in players.Keys) {
            GameMessage message = await ExpectAsync(players[id], type);
            if (peekId != 0)
                Assert.AreEqual(id == peekId, !string.IsNullOrEmpty(message.Secret));

            // Личные бонусы и подсказка о лодке могут отличаться. Остальное общее.
            if (message.Players != null) {
                foreach (Player player in message.Players) {
                    if (player.Id == id)
                        Assert.AreEqual(player.CardCount, message.Hand?.Count ?? 0);
                }
            }
            message.Hand = null;
            message.Secret = null;
            if (first == null)
                first = message;
            else
                Assert.AreEqual(first.ToJson(), message.ToJson());
        }
        Assert.IsNotNull(first);
        return first;
    }

    // Никто не убегает. Поднимаем ярость, пока Цербер не догонит героев.
    private static GameMessage NextMove(GameMessage state) {
        var move = new GameMessage { Type = "Move", Card = "4" };
        if (state.ActionPlayed) {
            move.Card = "End";
            return move;
        }
        foreach (Player player in state.Players!) {
            if (player.Id == state.CurrentId && player.Caught && !player.Used.Contains(2)) {
                move.Card = "2";
                move.Strong = true;
            }
        }
        return move;
    }

    [TestMethod]
    public async Task ClientRejectsCertificateOfAnotherServer() {
        // На обоих серверах имя localhost, но у каждого свой ключ.
        string otherCertificate = certificate + ".other.cer";
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        Task first = new TcpGameServer(Port, certificate).RunAsync(stop.Token);
        Task second = new TcpGameServer(Port + 1, otherCertificate).RunAsync(stop.Token);
        try {
            using var client = new TcpGameClient(Port, otherCertificate);
            await Assert.ThrowsAsync<AuthenticationException>(
                () => client.ConnectAsync("Alex"));
        }
        finally {
            stop.Cancel();
            await Task.WhenAll(first, second);
            File.Delete(certificate);
            File.Delete(otherCertificate);
        }
    }

    [TestMethod]
    public async Task FourClientsPlayUntilVictoryWithOneReplacement() {
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        var server = new TcpGameServer(Port, certificate);
        Task running = server.RunAsync(stop.Token);
        try {
            await JoinAsync("Alex");
            await JoinAsync("Maria");
            await JoinAsync("Ivan");
            GameMessage fourth = await JoinAsync("Oleg");
            GameMessage start = await ExpectBroadcastAsync("Start");
            int firstId = start.CurrentId;
            Player oleg = fourth.Players![3];

            TcpGameClient extra = await ConnectAsync("Max");
            await ExpectAsync(extra, "Error");
            await players[oleg.Id].PlacePointAsync(0.25f, 0.7f);
            GameMessage mark = await ExpectBroadcastAsync("PointAdded");
            Assert.AreEqual(oleg.Id, mark.Point!.PlayerId);
            Assert.AreEqual(oleg.Color, mark.Point.Color);

            // Данные о лодке получает только тот, кто её посмотрел.
            var peek = new GameMessage { Type = "Move", Card = "4", Strong = true, Boat = 1 };
            await players[firstId].PlayAsync(peek);
            GameMessage move = await ExpectBroadcastAsync("GameState", firstId);
            Assert.AreEqual(0, move.BoatSize);
            Assert.AreNotEqual(firstId, move.CurrentId);

            // Игрок вышел. Остальные видят паузу, а его метка остаётся.
            players[oleg.Id].Dispose();
            players.Remove(oleg.Id);
            foreach (TcpGameClient client in players.Values) {
                GameMessage update = await ExpectAsync(client, "Players");
                Assert.HasCount(3, update.Players!);
            }
            await players[move.CurrentId].PlayAsync(NextMove(move));
            await ExpectAsync(players[move.CurrentId], "Error");
            GameMessage replacement = await JoinAsync("Dima");
            Assert.IsNotNull(replacement.Points);
            Assert.HasCount(1, replacement.Points);
            Assert.AreEqual(oleg.Id, replacement.Points[0].PlayerId);
            Assert.AreEqual(oleg.Color, replacement.Points[0].Color);
            Assert.AreEqual(oleg.Seat, replacement.Players![3].Seat);
            Assert.AreEqual(oleg.Position, replacement.Players[3].Position);
            Assert.AreEqual(move.Rage, replacement.Rage);

            GameMessage state = await ExpectBroadcastAsync("Start");
            Assert.AreEqual(move.CurrentId, state.CurrentId);
            // Даже при одновременных кликах порядок меток должен совпасть у всех.
            var sends = new List<Task>();
            foreach (TcpGameClient client in players.Values)
                sends.Add(client.PlacePointAsync(0, 1));
            await Task.WhenAll(sends);
            var authors = new HashSet<int>();
            for (int i = 0; i < players.Count; i++) {
                GameMessage point = await ExpectBroadcastAsync("PointAdded");
                authors.Add(point.Point!.PlayerId);
            }
            Assert.HasCount(4, authors);

            // Добираем по две карты, затем проверяем оплату через настоящий TCP.
            for (int turn = 0; turn < 4; turn++) {
                await players[state.CurrentId].PlayAsync(new GameMessage { Card = "1" });
                state = await ExpectBroadcastAsync("GameState");
                await players[state.CurrentId].PlayAsync(new GameMessage { Card = "End" });
                state = await ExpectBroadcastAsync("GameState");
            }
            int actor = state.CurrentId;
            int helper = state.Players![0].Id;
            if (helper == actor) helper = state.Players[1].Id;
            await players[actor].PlayAsync(new GameMessage { Card = "3", Strong = true, TargetId = helper });
            for (int step = 0; step < 2; step++) {
                int recipient = actor;
                if (step == 1) recipient = helper;
                int question = 0;
                foreach (int id in players.Keys) {
                    var prompt = await ExpectAsync(players[id], "Choice");
                    Assert.AreEqual(recipient, prompt.PlayerId);
                    Assert.AreEqual(recipient == id, prompt.Options != null);
                    question = prompt.QuestionId;
                }
                await players[recipient].PlayAsync(new GameMessage { QuestionId = question, Answer = 1 });
            }
            state = await ExpectBroadcastAsync("GameState");
            Assert.AreEqual(4, Player.Find(state.Players!, helper)!.Position);
            Assert.AreEqual(3, Player.Find(state.Players!, actor)!.Position);

            for (int turn = 0; turn < 40 && state.CurrentId != 0; turn++) {
                await players[state.CurrentId].PlayAsync(NextMove(state));
                state = await ExpectBroadcastAsync("GameState");
            }
            Assert.AreEqual(0, state.CurrentId);
            GameMessage winner = await ExpectBroadcastAsync("Winner");
            Assert.IsFalse(string.IsNullOrWhiteSpace(winner.Text));
        }
        finally {
            foreach (TcpGameClient client in clients)
                client.Dispose();
            stop.Cancel();
            await running.WaitAsync(TimeSpan.FromSeconds(5));
            File.Delete(certificate);
            foreach (Task reader in readers) {
                try {
                    await reader.WaitAsync(TimeSpan.FromSeconds(5));
                }
                catch (Exception error) when (error is IOException || error is ObjectDisposedException ||
                                              error is OperationCanceledException) {
                    // При закрытии сокета завершается ожидающее чтение.
                }
            }
        }
    }
}
