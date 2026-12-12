using System.Net;

namespace ServerOris.Framework.Handlers;

class StaticFileHandler : Handler
{
    private string filePath = "login.html";
    private string siteFolder = Path.Combine(AppContext.BaseDirectory, "static");
    private string serverPath;

    public StaticFileHandler(string serverPath)
    {
        this.serverPath = serverPath;
    }
    public override async Task HandleRequest(HttpListenerContext context)
    {
        var request = context.Request;
        var response = context.Response;
        string path = request.Url!.LocalPath.Substring(serverPath.Length);


        if (path == "")
        {
            path = filePath;
        }

        if (path == "login")
        {
            path = filePath;
        }

        bool isFile = Path.HasExtension(path);
        if (isFile)
        {
            string requestedFile;
            try
            {
                requestedFile = Path.GetFullPath(Path.Combine(siteFolder, path));
            }
            catch (ArgumentException)
            {
                response.StatusCode = 404;
                response.Close();
                return;
            }

            if (!requestedFile.StartsWith(siteFolder + Path.DirectorySeparatorChar,
                    StringComparison.OrdinalIgnoreCase) || !File.Exists(requestedFile))
            {
                response.StatusCode = 404;
                response.Close();
                return;
            }

            string? mime = GetMimeType(requestedFile);
            if (mime == null)
            {
                response.StatusCode = 404;
                response.Close();
                return;
            }

            response.ContentType = mime;
            try
            {
                byte[] buffer = await File.ReadAllBytesAsync(requestedFile);
                response.ContentLength64 = buffer.Length;

                if (request.HttpMethod != "HEAD")
                {
                    await response.OutputStream.WriteAsync(buffer);
                }

            }
            catch (IOException)
            {
                Console.WriteLine("Не удалось прочитать или отправить файл");
            }
            catch (HttpListenerException)
            {
                Console.WriteLine("Клиент отключился");
            }
            finally
            {
                response.Close();
            }
        }
        else
        {
            await ForwardAsync(context);
        }
    }
    internal static string? GetMimeType(string path)
    {
        string extension = Path.GetExtension(path).ToLowerInvariant();
        switch (extension)
        {
            case ".html": return "text/html; charset=utf-8";
            case ".css": return "text/css; charset=utf-8";
            case ".js": return "text/javascript; charset=utf-8";
            case ".png": return "image/png";
            case ".jpg":
            case ".jpeg": return "image/jpeg";
            case ".webp": return "image/webp";
            case ".svg": return "image/svg+xml";
            case ".ico": return "image/x-icon";
            default: return null;
        }
    }
}