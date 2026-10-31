using System.Globalization;
using System.Net;
using MiniTemplateEngine;
using ServerOris.Framework.Attributes;
using ServerOris.Framework.Http;
using ServerOris.Services;

namespace ServerOris.Controllers;

[HttpController("inventory")]
public class InventoryController
{
    private static readonly InventoryService sharedService = new();
    private readonly InventoryService service;
    private readonly IHtmlTemplateRenderer renderer = new HtmlTemplateRenderer();

    public InventoryController() : this(sharedService)
    {
    }

    public InventoryController(InventoryService service)
    {
        ArgumentNullException.ThrowIfNull(service);
        this.service = service;
    }

    [Get("")]
    public HttpResult Index(string? minQuantity)
    {
        int? minimum = minQuantity is null ? null : ParseNumber(minQuantity, "minQuantity", 0);
        var items = service.GetAll(minimum);
        var model = new
        {
            MinQuantity = (minimum ?? 0).ToString(CultureInfo.InvariantCulture),
            HasItems = items.Count > 0,
            Items = items.Select(item => new
            {
                item.Id,
                Product = WebUtility.HtmlEncode(item.Product),
                item.Quantity,
                item.Status
            }).ToArray(),
            TotalActiveQuantity = service.GetTotalActiveQuantity(minimum)
        };

        string template = Path.Combine(AppContext.BaseDirectory, "Templates", "Inventory", "list.html");
        return HttpResult.Html(renderer.RenderFromFile(template, model));
    }

    [Get("details")]
    public HttpResult Details(string? id)
    {
        var item = service.GetById(ParseNumber(id, "id", 1));
        var model = new
        {
            item.Id,
            Product = WebUtility.HtmlEncode(item.Product),
            item.Quantity,
            item.Status,
            IsActive = item.Status == "active"
        };

        string template = Path.Combine(AppContext.BaseDirectory, "Templates", "Inventory", "details.html");
        return HttpResult.Html(renderer.RenderFromFile(template, model));
    }

    [Post("create")]
    public HttpResult Create(string? product, string? quantity)
    {
        var item = service.Create(product, ParseNumber(quantity, "quantity", 1));
        return HttpResult.Redirect("/inventory/details?id=" + item.Id.ToString(CultureInfo.InvariantCulture));
    }

    [Put("update")]
    public HttpResult Update(string? id, string? product, string? quantity, string? status)
    {
        service.Update(ParseNumber(id, "id", 1), product, ParseNumber(quantity, "quantity", 1), status);
        return HttpResult.NoContent();
    }

    private static int ParseNumber(string? value, string name, int minimum)
    {
        if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int result) || result < minimum)
        {
            throw new ArgumentException($"{name}: ожидается целое число не меньше {minimum}.");
        }

        return result;
    }
}
