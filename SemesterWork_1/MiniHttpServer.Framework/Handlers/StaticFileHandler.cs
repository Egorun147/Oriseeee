using System.Net;
using MiniHttpServer.Framework.Results;

namespace MiniHttpServer.Framework.Handlers;

public class StaticFileHandler : Handler
{
    private static readonly Dictionary<string, string> contentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".html"] = "text/html; charset=utf-8",
        [".css"] = "text/css; charset=utf-8",
        [".js"] = "text/javascript; charset=utf-8",
        [".png"] = "image/png",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".gif"] = "image/gif",
        [".webp"] = "image/webp",
        [".svg"] = "image/svg+xml",
        [".ico"] = "image/x-icon",
        [".woff2"] = "font/woff2"
    };

    private readonly string siteFolder;
    private readonly string serverPath;

    public StaticFileHandler(string serverPath, string? siteFolder = null)
    {
        this.serverPath = serverPath;
        this.siteFolder = Path.GetFullPath(siteFolder ?? Path.Combine(AppContext.BaseDirectory, "static"));
    }

    public override async Task HandleRequest(HttpListenerContext context)
    {
        string localPath = context.Request.Url!.LocalPath;
        string path = localPath.StartsWith(serverPath, StringComparison.OrdinalIgnoreCase)
            ? localPath[serverPath.Length..]
            : localPath.TrimStart('/');

        if (!Path.HasExtension(path))
        {
            if (Successor != null)
            {
                await Successor.HandleRequest(context);
            }
            else
            {
                await SendAsync(context, new ErrorResult(404));
            }

            return;
        }

        string? file = ResolveFile(path);

        if (file == null || !contentTypes.TryGetValue(Path.GetExtension(file), out string? contentType))
        {
            await SendAsync(context, new ErrorResult(404, "Файл не найден"));
            return;
        }

        HttpListenerResponse response = context.Response;

        try
        {
            byte[] buffer = await File.ReadAllBytesAsync(file);
            response.ContentType = contentType;
            response.ContentLength64 = buffer.Length;

            if (context.Request.HttpMethod != "HEAD")
            {
                await response.OutputStream.WriteAsync(buffer);
            }
        }
        catch (Exception exception) when (exception is IOException or HttpListenerException or UnauthorizedAccessException)
        {
            Console.WriteLine("Не удалось отправить файл: " + exception.Message);
        }
        finally
        {
            response.Close();
        }
    }

    public string? ResolveFile(string relativePath)
    {
        try
        {
            string fullPath = Path.GetFullPath(Path.Combine(siteFolder, relativePath.TrimStart('/', '\\')));

            if (!fullPath.StartsWith(siteFolder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || !File.Exists(fullPath))
            {
                return null;
            }

            return fullPath;
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }
    }

    private static async Task SendAsync(HttpListenerContext context, IHttpResult result)
    {
        try
        {
            await result.ExecuteAsync(context);
        }
        catch (Exception exception) when (exception is HttpListenerException or ObjectDisposedException or InvalidOperationException)
        {
            Console.WriteLine("Клиент отключился");
        }
    }
}
