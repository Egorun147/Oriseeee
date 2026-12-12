using System.Net;
using MiniHttpServer.Framework.Handlers;
using MiniHttpServer.Framework.Results;

namespace MiniHttpServer.Framework;

public class HttpServer
{
    private readonly HttpListener server;
    private readonly Handler handler;
    private volatile bool isStopping;

    public HttpServer(string urlPrefix, ControllerHandler controllerHandler, string? staticFolder = null)
    {
        server = new HttpListener();
        server.Prefixes.Add(urlPrefix);
        
        string address = urlPrefix.Replace("://+", "://localhost").Replace("://*", "://localhost");
        string serverPath = new Uri(address).AbsolutePath;

        var staticFiles = new StaticFileHandler(serverPath, staticFolder);
        staticFiles.Successor = controllerHandler;
        handler = staticFiles;
    }

    public bool IsListening => server.IsListening;

    public void Start()
    {
        isStopping = false;
        server.Start();
        Console.WriteLine("Сервер запущен");
    }

    public async Task ListenAsync()
    {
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
            catch (ObjectDisposedException)
            {
                break;
            }
            catch (Exception exception)
            {
                Console.WriteLine("Ошибка приёма запроса: " + exception.Message);
                continue;
            }

            _ = Task.Run(() => ProcessAsync(context));
        }
    }

    private async Task ProcessAsync(HttpListenerContext context)
    {
        try
        {
            await handler.HandleRequest(context);
        }
        catch (Exception exception)
        {
            Console.WriteLine("Необработанная ошибка: " + exception);

            try
            {
                await new ErrorResult(500).ExecuteAsync(context);
            }
            catch (Exception)
            {
                try
                {
                    context.Response.Abort();
                }
                catch (Exception)
                {
                }
            }
        }
    }

    public void Stop()
    {
        isStopping = true;

        if (server.IsListening)
        {
            server.Stop();
        }

        Console.WriteLine("Сервер остановлен");
    }
}
