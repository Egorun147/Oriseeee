using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using Game.Shared;

namespace Game.Server;

public class ClientHandler {
    private readonly TcpClient socket;
    private readonly TcpGameServer server;
    private readonly Channel<string> outgoing = Channel.CreateBounded<string>(64);
    private readonly CancellationTokenSource slowClient = new CancellationTokenSource();
    public int PlayerId { get; set; }

    public ClientHandler(TcpClient socket, TcpGameServer server) {
        this.socket = socket;
        this.server = server;
    }

    public async Task ProcessAsync(X509Certificate2 certificate, CancellationToken stop) {
        using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(stop, slowClient.Token);
        using var stream = new SslStream(socket.GetStream());
        Task sending = Task.CompletedTask;
        try {
            // До первого успешного Join разрешаем ждать не больше 15 секунд.
            lifetime.CancelAfter(TimeSpan.FromSeconds(15));
            var options = new SslServerAuthenticationOptions { ServerCertificate = certificate };
            await stream.AuthenticateAsServerAsync(options, lifetime.Token);
            sending = SendAsync(stream, lifetime.Token);
            using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);

            while (!lifetime.IsCancellationRequested) {
                string? line = await ReadRequestAsync(reader, lifetime.Token);
                if (line == null) break;

                try {
                    server.Handle(this, GameMessage.FromJson(line));
                }
                catch (JsonException) {
                    Error("Неверный формат JSON.");
                }
                if (PlayerId == 0) break;
                lifetime.CancelAfter(Timeout.Infinite);
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception error) {
            Console.WriteLine("Соединение прервано: " + error.Message);
        }
        finally {
            server.Disconnect(this);
            outgoing.Writer.TryComplete();
            await sending;
            socket.Dispose();
            slowClient.Dispose();
        }
    }

    private static async Task<string?> ReadRequestAsync(StreamReader reader, CancellationToken token) {
        // Ограничиваем длину ещё до разбора JSON. StreamReader сам буферизует TCP-данные.
        var line = new StringBuilder();
        var symbol = new char[1];
        while (await reader.ReadAsync(symbol.AsMemory(), token) != 0) {
            if (symbol[0] == '\n') return line.ToString();
            if (line.Length >= 2048)
                throw new InvalidDataException("Слишком длинная команда.");
            line.Append(symbol[0]);
        }
        return null;
    }

    public void Error(string text) {
        Enqueue(new GameMessage { Type = "Error", Text = text });
    }

    public void Enqueue(GameMessage message) {
        // Сразу делаем строку, чтобы следующий ход не изменил уже подготовленный ответ.
        if (!outgoing.Writer.TryWrite(message.ToJson()))
            _ = slowClient.CancelAsync();
    }

    private async Task SendAsync(SslStream stream, CancellationToken token) {
        var writer = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true);
        writer.NewLine = "\n";
        writer.AutoFlush = true;
        try {
            // Только этот метод пишет клиенту. Сообщения уходят по порядку.
            await foreach (string line in outgoing.Reader.ReadAllAsync(token))
                await writer.WriteLineAsync(line.AsMemory(), token);
        }
        catch (OperationCanceledException) { }
        catch (Exception error) {
            Console.WriteLine("Ошибка отправки: " + error.Message);
            socket.Dispose();
        }
    }
}
