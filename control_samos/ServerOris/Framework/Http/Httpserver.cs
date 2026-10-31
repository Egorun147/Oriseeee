using System.Net;
using ServerOris.Framework.Handlers;
namespace ServerOris;

public class HttpServer
{
    private readonly HttpListener server;
    private string templatePath = Path.Combine(AppContext.BaseDirectory, "Templates", "Inventory", "list.html");
    private string serverPath;
    private volatile bool isStopping;

    public HttpServer(string urlPrefix)
    {
        server = new HttpListener();
        server.Prefixes.Add(urlPrefix);
        serverPath = new Uri(urlPrefix).AbsolutePath;
    }

    public void Start()
    {
        if (!File.Exists(templatePath))
        {
            Console.WriteLine("Ошибка: шаблон списка товаров не найден!");
            Console.WriteLine("Сервер не может быть запущен.");
            return;
        }

        isStopping = false;
        server.Start();
        Console.WriteLine("Сервер запущен");
    }

    public async Task ListenAsync()
    {
        if (!server.IsListening)
        {
            return;
        }
        var handler = new StaticFileHandler(serverPath);
        handler.Succesor = new ControllerHandler(serverPath);
        while (server.IsListening)
        {
            HttpListenerContext context;
            try
            {
                context = await server.GetContextAsync();
            }
            catch (HttpListenerException) when (isStopping || !server.IsListening)
            {
                break;
            }

            var request = context.Request;
            var response = context.Response;

            string path = request.Url!.LocalPath.Substring(serverPath.Length);

            if (request.HttpMethod == "POST" || !Path.HasExtension(path) ||
                Path.GetExtension(path).Equals(".html", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine($"Запрос: {request.HttpMethod} {request.Url.PathAndQuery}");
            }
            
            await handler.HandleRequest(context);
            
        }
    }

    public void Stop()
    {
        isStopping = true;
        server.Stop();
        Console.WriteLine("Сервер всё...");
    }
}
