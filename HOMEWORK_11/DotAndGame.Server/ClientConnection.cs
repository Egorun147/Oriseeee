using System.Net.Sockets;
using System.Text;

internal sealed class ClientConnection
{
    private readonly TcpClient socket;
    private readonly ChatServer server;
    private readonly SemaphoreSlim writeLock = new SemaphoreSlim(1);
    private StreamWriter? writer;

    public ClientConnection(TcpClient socket, ChatServer server)
    {
        this.socket = socket;
        this.server = server;
    }

    public async Task ProcessAsync(CancellationToken stopToken)
    {
        string? userName = null;
        bool joined = false;

        try
        {
            NetworkStream stream = socket.GetStream();
            using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
            var connectionWriter = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true)
            {
                NewLine = "\n",
                AutoFlush = true
            };

            // Первая строка становится именем. Следующие строки служат сообщениями.
            userName = await reader.ReadLineAsync(stopToken);
            if (string.IsNullOrWhiteSpace(userName))
            {
                return;
            }

            userName = userName.Trim();
            writer = connectionWriter;
            server.AddClient(this);
            joined = true;
            await server.BroadcastAsync(userName + " вошёл в чат", stopToken);

            while (!stopToken.IsCancellationRequested)
            {
                string? message = await reader.ReadLineAsync(stopToken);
                if (message == null)
                {
                    break;
                }

                if (!string.IsNullOrWhiteSpace(message))
                {
                    await server.BroadcastAsync(userName + ": " + message, stopToken);
                }
            }
        }
        catch (OperationCanceledException) when (stopToken.IsCancellationRequested)
        {
        }
        catch (Exception error) when (error is IOException || error is SocketException || error is ObjectDisposedException)
        {
            if (!stopToken.IsCancellationRequested)
            {
                Console.WriteLine("Соединение прервано: " + error.Message);
            }
        }
        finally
        {
            server.RemoveClient(this);
            Close();
            if (joined && !stopToken.IsCancellationRequested)
            {
                await server.BroadcastAsync(userName + " покинул чат", stopToken);
            }
        }
    }

    public async Task SendAsync(string message, CancellationToken stopToken)
    {
        try
        {
            // В один поток записи в каждый момент пишет только одна рассылка.
            await writeLock.WaitAsync(stopToken);
            try
            {
                StreamWriter? output = writer;
                if (output != null)
                {
                    await output.WriteLineAsync(message.AsMemory(), stopToken);
                }
            }
            finally
            {
                writeLock.Release();
            }
        }
        catch (OperationCanceledException) when (stopToken.IsCancellationRequested)
        {
        }
        catch (Exception error) when (error is IOException || error is SocketException || error is ObjectDisposedException)
        {
            server.RemoveClient(this);
            Close();
        }
    }

    public void Close()
    {
        socket.Dispose();
    }
}
