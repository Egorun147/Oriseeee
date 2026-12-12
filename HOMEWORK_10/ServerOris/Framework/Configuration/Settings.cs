using System.Text.Json;

namespace ServerOris;

public class Settings
{
    public Server Server { get; set; } = new Server();
    public string ConnectionString { get; set; } = "";

    public static Settings Load()
    {
        string path = System.IO.Path.Combine(AppContext.BaseDirectory, "Settings.json");

        if (!File.Exists(path))
        {
            return new Settings();
        }

        return JsonSerializer.Deserialize<Settings>(File.ReadAllText(path)) ?? new Settings();
    }
}

public class Server
{
    public string Port { get; set; } = "2323";
    public string Host { get; set; } = "127.0.0.1";
    public string Path { get; set; } = "connection/";
}
