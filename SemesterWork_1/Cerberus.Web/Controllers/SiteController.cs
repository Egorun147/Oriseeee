using System.Globalization;
using System.Net;
using MiniHttpServer.Framework.Controllers;

namespace Cerberus.Web.Controllers;

public abstract class SiteController : BaseController
{
    protected static string H(string? value) => WebUtility.HtmlEncode(value ?? "");

    protected static string Date(DateTime value) =>
        value.ToLocalTime().ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture);

    protected static string Error(Dictionary<string, string> errors, string field)
    {
        if (errors.TryGetValue(field, out string? message))
        {
            return H(message);
        }

        return "";
    }

    protected static object[] Options(IEnumerable<(string Value, string Label)> items, string? selected)
    {
        var options = new List<object>();
        foreach ((string Value, string Label) item in items)
        {
            options.Add(new
            {
                Value = H(item.Value),
                Label = H(item.Label),
                Selected = string.Equals(item.Value, selected, StringComparison.OrdinalIgnoreCase)
            });
        }

        return options.ToArray();
    }

    protected static string SafeReturnUrl(string? returnUrl)
    {
        if (string.IsNullOrWhiteSpace(returnUrl) || !returnUrl.StartsWith('/') ||
            returnUrl.StartsWith("//") || returnUrl.StartsWith("/\\") || returnUrl.Contains('\r') || returnUrl.Contains('\n'))
        {
            return "/";
        }

        return returnUrl;
    }
}
