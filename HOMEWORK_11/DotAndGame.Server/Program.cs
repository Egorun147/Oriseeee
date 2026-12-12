using System.Net.Sockets;

using var stop = new CancellationTokenSource();
Console.CancelKeyPress += StopServer;

try
{
    var server = new ChatServer();
    await server.RunAsync(stop.Token);
}
catch (SocketException error)
{
    Console.Error.WriteLine("Не удалось запустить сервер: " + error.Message);
    Environment.ExitCode = 1;
}
finally
{
    Console.CancelKeyPress -= StopServer;
}

void StopServer(object? sender, ConsoleCancelEventArgs args)
{
    args.Cancel = true;
    stop.Cancel();
}
