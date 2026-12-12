using System.Text.Json;

namespace MiniHttpServer.Framework.Configuration;

public class Settings
{
    public ServerSettings Server { get; set; } = new();
    public string ConnectionString { get; set; } = string.Empty;

    public static Settings Load(string? path = null)
    {
        path ??= Path.Combine(AppContext.BaseDirectory, "Settings.json");
        Settings settings = new();

        try
        {
            if (File.Exists(path))
            {
                settings = JsonSerializer.Deserialize<Settings>(File.ReadAllText(path)) ?? new Settings();
            }
        }
        catch (JsonException exception)
        {
            Console.WriteLine("Settings.json повреждён, используются значения по умолчанию: " + exception.Message);
        }

        settings.ApplyEnvironment(Environment.GetEnvironmentVariable);
        return settings;
    }

    public void ApplyEnvironment(Func<string, string?> getVariable)
    {
        string? connection = getVariable("ConnectionStrings__Default");
        string? host = getVariable("Server__Host");
        string? port = getVariable("Server__Port");

        if (!string.IsNullOrWhiteSpace(connection)) ConnectionString = connection;
        if (!string.IsNullOrWhiteSpace(host)) Server.Host = host;
        if (!string.IsNullOrWhiteSpace(port)) Server.Port = port;
    }

    public string BuildUrlPrefix()
    {
        string path = (Server.Path ?? "").Trim('/');
        return $"http://{Server.Host}:{Server.Port}/" + (path.Length > 0 ? path + "/" : "");
    }
}

public class ServerSettings
{
    public string Port { get; set; } = "2323";
    public string Host { get; set; } = "localhost";
    public string Path { get; set; } = "";
}
