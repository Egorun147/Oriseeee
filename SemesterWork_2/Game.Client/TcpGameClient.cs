using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using Game.Shared;

namespace Game.Client;

public class TcpGameClient : IDisposable {
    private readonly TcpClient socket = new TcpClient();
    private readonly SemaphoreSlim writing = new SemaphoreSlim(1);
    private readonly int port;
    private readonly string certificatePath;
    private SslStream? stream;
    private StreamWriter? writer;
    public event Func<GameMessage, Task>? MessageReceived;

    public TcpGameClient(int port = GameMessage.Port, string? certificatePath = null) {
        this.port = port;
        this.certificatePath = certificatePath ?? GameMessage.CertificatePath;
    }

    public async Task ConnectAsync(string name) {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await socket.ConnectAsync(IPAddress.Loopback, port, timeout.Token);
        stream = new SslStream(socket.GetStream());

        // Доверяем только открытому сертификату локального сервера.
        // Имя localhost и срок действия проверяет сам SslStream.
        using var trusted = X509CertificateLoader.LoadCertificateFromFile(certificatePath);
        var policy = new X509ChainPolicy();
        policy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        policy.CustomTrustStore.Add(trusted);
        policy.RevocationMode = X509RevocationMode.NoCheck; // У локального сертификата нет службы отзыва.
        var options = new SslClientAuthenticationOptions {
            TargetHost = "localhost",
            CertificateChainPolicy = policy
        };
        await stream.AuthenticateAsClientAsync(options, timeout.Token);

        writer = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true);
        writer.NewLine = "\n";
        writer.AutoFlush = true;
        await SendAsync(new GameMessage { Type = "Join", Name = name });
    }

    public Task PlayAsync(GameMessage move) {
        move.Type = "Move";
        return SendAsync(move);
    }

    public Task PlacePointAsync(float x, float y) {
        return SendAsync(new GameMessage { Type = "PlacePoint", X = x, Y = y });
    }

    private async Task SendAsync(GameMessage message) {
        if (writer == null)
            throw new InvalidOperationException("Сначала подключитесь к серверу.");

        // Клик на поле и нажатие кнопки могут произойти почти одновременно.
        await writing.WaitAsync();
        try {
            await writer.WriteLineAsync(message.ToJson());
        }
        finally {
            writing.Release();
        }
    }

    public async Task ReceiveAsync() {
        if (stream == null)
            throw new InvalidOperationException("Нет подключения.");
        using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
        while (true) {
            string? line = await reader.ReadLineAsync().ConfigureAwait(false);
            if (line == null) return;
            // Дожидаемся отрисовки хода, чтобы следующий ответ не прервал анимацию.
            var handler = MessageReceived;
            if (handler != null)
                await handler(GameMessage.FromJson(line)).ConfigureAwait(false);
        }
    }

    public void Dispose() {
        socket.Dispose();
        stream?.Dispose();
    }
}
