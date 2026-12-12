using System.Net;
using MiniHttpServer.HtmlTemplating;

namespace MiniHttpServer.Framework.Errors;

public static class ErrorPage
{
    private static readonly IHtmlTemplateRenderer renderer = new HtmlTemplateRenderer();

    public static string TemplatesFolder { get; set; } = Path.Combine(AppContext.BaseDirectory, "Templates");

    public static string Title(int statusCode) => statusCode switch
    {
        400 => "Некорректный запрос",
        401 => "Требуется вход",
        403 => "Доступ запрещён",
        404 => "Страница не найдена",
        405 => "Метод не поддерживается",
        503 => "Сервис временно недоступен",
        _ => "Ошибка на сервере"
    };

    public static string Render(int statusCode, string? message)
    {
        string title = Title(statusCode);
        var model = new
        {
            StatusCode = statusCode,
            Title = WebUtility.HtmlEncode(title),
            Message = WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(message) ? title : message)
        };

        try
        {
            string path = Path.Combine(TemplatesFolder, "Error.html");

            if (File.Exists(path))
            {
                return renderer.RenderFromFile(path, model);
            }
        }
        catch (Exception exception)
        {
            Console.WriteLine("Ошибка шаблона страницы ошибки: " + exception.Message);
        }

        return $"<!DOCTYPE html><html lang=\"ru\"><head><meta charset=\"utf-8\"><title>{model.StatusCode} {model.Title}</title></head>" +
               $"<body><h1>{model.StatusCode} — {model.Title}</h1><p>{model.Message}</p><p><a href=\"/\">На главную</a></p></body></html>";
    }
}
