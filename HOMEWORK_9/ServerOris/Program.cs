using ServerOris;

Settings settings = Settings.Load();
string address = $"http://{settings.Server.Host}:{settings.Server.Port}/{settings.Server.Path}";
var server = new HttpServer(address, typeof(ServerOris.Controllers.UserController).Assembly);

server.Start();
Console.WriteLine("Сайт: " + address);
Console.WriteLine("Для остановки введи exit или нажми Ctrl+C.");

var stopSignal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    stopSignal.TrySetResult();
};

Task listening = server.ListenAsync();
if (!Console.IsInputRedirected)
{
    // Чтение команд идёт отдельно от приёма HTTP-запросов.
    _ = Task.Run(ReadStopCommand);
}

await Task.WhenAny(stopSignal.Task, listening);
server.Stop();
await listening;

void ReadStopCommand()
{
    string? command = Console.ReadLine();
    while (command != null)
    {
        if (command.Trim().Equals("exit", StringComparison.OrdinalIgnoreCase))
        {
            stopSignal.TrySetResult();
            return;
        }

        command = Console.ReadLine();
    }
}
