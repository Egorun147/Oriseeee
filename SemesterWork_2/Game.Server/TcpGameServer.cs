using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Game.Shared;

namespace Game.Server;

public class TcpGameServer {
    private readonly TcpListener listener;
    private readonly string certificatePath;
    private readonly GameState game = new GameState();
    private readonly List<ClientHandler> clients = new List<ClientHandler>();

    public TcpGameServer(int port = GameMessage.Port, string? certificatePath = null) {
        listener = new TcpListener(IPAddress.Loopback, port);
        this.certificatePath = certificatePath ?? GameMessage.CertificatePath;
    }

    public async Task RunAsync(CancellationToken stop) {
        listener.Start();
        var tasks = new List<Task>();
        try {
            using X509Certificate2 certificate = CreateCertificate();
            Console.WriteLine("Цербер · " + listener.LocalEndpoint + " · остановка Ctrl+C");
            while (!stop.IsCancellationRequested) {
                TcpClient socket = await listener.AcceptTcpClientAsync(stop);
                var client = new ClientHandler(socket, this);
                tasks.RemoveAll(task => task.IsCompleted);
                tasks.Add(client.ProcessAsync(certificate, stop));
            }
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested) {
        }
        finally {
            listener.Stop();
            await Task.WhenAll(tasks);
        }
    }

    private X509Certificate2 CreateCertificate() {
        using RSA key = RSA.Create(2048);
        var request = new CertificateRequest("CN=localhost", key, HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);
        var names = new SubjectAlternativeNameBuilder();
        names.AddDnsName("localhost");
        names.AddIpAddress(IPAddress.Loopback);
        request.CertificateExtensions.Add(names.Build());
        DateTimeOffset now = DateTimeOffset.UtcNow;
        using X509Certificate2 certificate = request.CreateSelfSigned(now.AddMinutes(-1), now.AddDays(30));

        // На диске только открытый сертификат. Закрытый ключ остаётся у сервера.
        Directory.CreateDirectory(Path.GetDirectoryName(certificatePath)!);
        File.WriteAllBytes(certificatePath, certificate.Export(X509ContentType.Cert));
        // Windows требует загрузить ключ через системный провайдер для SslStream.
        byte[] pfx = certificate.Export(X509ContentType.Pfx);
        return X509CertificateLoader.LoadPkcs12(pfx, null);
    }

    public void Handle(ClientHandler client, GameMessage message) {
        // Один запрос за раз меняет игру и ставит ответы в очереди. Здесь нет записи в сеть.
        lock (game) {
            if (client.PlayerId == 0) {
                Join(client, message);
                return;
            }

            switch (message.Type) {
                case "Move":
                    Move(client, message);
                    break;
                case "PlacePoint":
                    PlacePoint(client, message);
                    break;
                default:
                    client.Error("Неизвестная или недоступная команда.");
                    break;
            }
        }
    }

    private void Join(ClientHandler client, GameMessage message) {
        if (message.Type != "Join") {
            client.Error("Сначала отправьте Join.");
            return;
        }

        string? error = game.Join(message.Name ?? "", out Player? player);
        if (error != null || player == null) {
            client.Error(error ?? "Ошибка входа.");
            return;
        }

        client.PlayerId = player.Id;
        clients.Add(client);
        SendPlayers();
        // Новичку нужны и старые метки. Дальше передаём только новые.
        SendState(client, "GameState", true);
        if (game.CurrentId != 0) {
            foreach (ClientHandler other in clients)
                SendState(other, "Start", false);
        }
    }

    private void SendState(ClientHandler client, string type, bool includePoints) {
        // У всех одна доска, но только владелец видит свою руку и подсмотренную лодку.
        var state = new GameMessage {
            Type = type, Players = game.Players, CurrentId = game.CurrentId,
            DogPosition = game.DogPosition, Rage = game.Rage, Speed = game.Speed,
            BoatSize = game.BoatSize, ActionPlayed = game.ActionPlayed,
            BonusPlayed = game.BonusPlayed, Text = game.LastEvent,
            Hand = game.Hand(client.PlayerId), Secret = game.Secret(client.PlayerId)
        };
        if (includePoints)
            state.Points = game.Points;
        else if (type == "GameState")
            state.HuntEnd = game.HuntEnd;
        client.Enqueue(state);
    }

    private void Move(ClientHandler client, GameMessage message) {
        string? error = game.Play(client.PlayerId, message);
        if (error != null) {
            client.Error(error);
            return;
        }

        foreach (ClientHandler other in clients) {
            if (game.Waiting)
                other.Enqueue(game.QuestionFor(other.PlayerId));
            else
                SendState(other, "GameState", false);
        }
        if (game.Result.Length > 0)
            Broadcast(new GameMessage { Type = "Winner", Text = game.Result });
    }

    private void PlacePoint(ClientHandler client, GameMessage message) {
        string? error = game.PlacePoint(client.PlayerId, message.X ?? -1, message.Y ?? -1);
        if (error != null) {
            client.Error(error);
            return;
        }
        GamePoint point = game.Points[game.Points.Count - 1];
        Broadcast(new GameMessage { Type = "PointAdded", Point = point });
    }

    public void Disconnect(ClientHandler client) {
        lock (game) {
            if (clients.Remove(client)) {
                game.Leave(client.PlayerId);
                SendPlayers();
            }
        }
    }

    private void SendPlayers() {
        foreach (ClientHandler client in clients) {
            client.Enqueue(new GameMessage {
                Type = "Players", PlayerId = client.PlayerId, Players = game.Players
            });
        }
    }

    private void Broadcast(GameMessage message) {
        foreach (ClientHandler client in clients)
            client.Enqueue(message);
    }
}
