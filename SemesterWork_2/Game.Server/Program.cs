using Game.Server;

using var stop = new CancellationTokenSource();
Console.CancelKeyPress += StopServer;

try {
    var server = new TcpGameServer();
    await server.RunAsync(stop.Token);
}
catch (Exception error) {
    Console.Error.WriteLine("Не удалось запустить сервер: " + error.Message);
    Environment.ExitCode = 1;
}

void StopServer(object? sender, ConsoleCancelEventArgs args) {
    args.Cancel = true;
    stop.Cancel();
}
