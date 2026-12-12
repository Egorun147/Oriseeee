using System.Net;
using System.Net.Sockets;

internal sealed class ChatServer
{
    private readonly TcpListener listener = new TcpListener(IPAddress.Any, 8888);
    private readonly List<ClientConnection> clients = new List<ClientConnection>();

    public async Task RunAsync(CancellationToken stopToken)
    {
        listener.Start();
        Console.WriteLine("Сервер слушает TCP-порт 8888. Для остановки нажмите Ctrl+C.");

        try
        {
            while (!stopToken.IsCancellationRequested)
            {
                TcpClient socket = await listener.AcceptTcpClientAsync(stopToken);
                var connection = new ClientConnection(socket, this);

                // Клиент обрабатывается отдельно. Сервер сразу может ждать следующего подключения.
                _ = connection.ProcessAsync(stopToken);
            }
        }
        catch (OperationCanceledException) when (stopToken.IsCancellationRequested)
        {
        }
        finally
        {
            listener.Stop();
            foreach (ClientConnection connection in GetClients())
            {
                connection.Close();
            }
        }
    }

    public void AddClient(ClientConnection connection)
    {
        lock (clients)
        {
            clients.Add(connection);
        }
    }

    public void RemoveClient(ClientConnection connection)
    {
        lock (clients)
        {
            clients.Remove(connection);
        }
    }

    public async Task BroadcastAsync(string message, CancellationToken stopToken)
    {
        Console.WriteLine(message);
        foreach (ClientConnection connection in GetClients())
        {
            await connection.SendAsync(message, stopToken);
        }
    }

    private ClientConnection[] GetClients()
    {
        // Список может меняться во время отправки. Работаем с его копией.
        lock (clients)
        {
            return clients.ToArray();
        }
    }
}
