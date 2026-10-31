using System.Net;
using System.Text;
using System.Text.Json;
using ServerOris;

string settingsPath = Path.Combine(AppContext.BaseDirectory, "Settings.json");
string settingsJson = File.ReadAllText(settingsPath);

Settings setting = JsonSerializer.Deserialize<Settings>(settingsJson)
    ?? throw new InvalidOperationException("Не удалось прочитать настройки сервера.");

string urlPrefix =
    $"http://{setting.Server.Host}:{setting.Server.Port}/{setting.Server.Path}";

HttpServer server = new HttpServer(urlPrefix);

server.Start();

Console.WriteLine("Вот ссилка: " + urlPrefix);
Console.WriteLine("Склад: " + urlPrefix + "inventory");

Task listenTask = server.ListenAsync();

while (Console.ReadLine() is string command && command != "exit")
{
}

server.Stop();
await listenTask;
