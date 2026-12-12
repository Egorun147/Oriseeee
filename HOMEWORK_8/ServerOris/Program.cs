using System.Net;
using System.Text;
using System.Text.Json;
using ServerOris;

string settingsJson = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Settings.json"));

Settings setting = JsonSerializer.Deserialize<Settings>(settingsJson) ?? new Settings();

string urlPrefix =
    $"http://{setting.Server.Host}:{setting.Server.Port}/{setting.Server.Path}";

HttpServer server = new HttpServer(urlPrefix, typeof(ServerOris.Controllers.AuthController).Assembly);

server.Start();

Console.WriteLine("Вот ссилка: " + urlPrefix);

Task listenTask = server.ListenAsync();

string? command;

do
{
    command = Console.ReadLine();
} while (command != null && command != "exit");

server.Stop();
await listenTask;
