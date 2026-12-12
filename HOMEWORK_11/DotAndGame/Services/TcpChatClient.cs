using System.Net.Sockets;
using System.Text;

namespace DotAndGame.Services;

public sealed class TcpChatClient : IDisposable
{
    public const int Port = 8888;

    private readonly TcpClient socket = new TcpClient();
    private StreamReader? reader;
    private StreamWriter? writer;

    public event Action<string>? MessageReceived;

    public async Task ConnectAsync(string host, int port, string userName)
    {
        CheckLine(userName);
        if (writer != null)
        {
            throw new InvalidOperationException("Клиент уже подключён.");
        }

        await socket.ConnectAsync(host, port).ConfigureAwait(false);
        NetworkStream stream = socket.GetStream();
        reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
        writer = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true)
        {
            NewLine = "\n",
            AutoFlush = true
        };

        // Имя отправляется первым в том же потоке, что и сообщения.
        await writer.WriteLineAsync(userName).ConfigureAwait(false);
    }

    public async Task SendMessageAsync(string message)
    {
        CheckLine(message);
        StreamWriter? output = writer;
        if (output == null)
        {
            throw new InvalidOperationException("Нет подключения к серверу.");
        }

        await output.WriteLineAsync(message).ConfigureAwait(false);
    }

    public async Task ReceiveMessagesAsync()
    {
        StreamReader? input = reader;
        if (input == null)
        {
            throw new InvalidOperationException("Нет подключения к серверу.");
        }

        while (true)
        {
            string? message = await input.ReadLineAsync().ConfigureAwait(false);
            if (message == null)
            {
                return;
            }

            MessageReceived?.Invoke(message);
        }
    }

    public void Dispose()
    {
        // Закрытие сокета завершает ожидающее чтение. Reader и Writer работают поверх того же сокета.
        socket.Dispose();
    }

    private static void CheckLine(string line)
    {
        if (string.IsNullOrWhiteSpace(line) || line.Contains('\r') || line.Contains('\n'))
        {
            throw new ArgumentException("Введите одну непустую строку.");
        }
    }
}
