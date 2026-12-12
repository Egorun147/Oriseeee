using System.Text.RegularExpressions;

namespace Cerberus.Web.Services;

public static class HtmlSanitizer
{
    private const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant;
    private static readonly TimeSpan Timeout = TimeSpan.FromMilliseconds(500);

    private static readonly Regex DangerousBlocks = new(
        @"<\s*(script|style|iframe|object|embed|noscript|template|svg|math)\b[^>]*>.*?<\s*/\s*\1\s*>", Options, Timeout);

    private static readonly Regex DangerousTags = new(
        @"<\s*/?\s*(script|style|iframe|object|embed|link|meta|base|form|input|button|textarea|select|noscript|template|svg|math|frame|frameset|applet)\b[^>]*>", Options, Timeout);

    private static readonly Regex EventAttributes = new(
        @"\s+on[a-z0-9_-]+\s*=\s*(""[^""]*""|'[^']*'|[^\s>]+)", Options, Timeout);

    private static readonly Regex DangerousUrls = new(
        @"(\s(?:href|src|xlink:href|action|formaction)\s*=\s*)(""\s*(?:javascript|vbscript|data)\s*:[^""]*""|'\s*(?:javascript|vbscript|data)\s*:[^']*'|(?:javascript|vbscript|data)\s*:[^\s>]*)", Options, Timeout);

    private static readonly Regex StyleExpressions = new(
        @"\sstyle\s*=\s*(""[^""]*(expression|url\s*\(|javascript:)[^""]*""|'[^']*(expression|url\s*\(|javascript:)[^']*')", Options, Timeout);

    public static string Sanitize(string? html)
    {
        if (string.IsNullOrEmpty(html))
        {
            return string.Empty;
        }

        string result = html;

        try
        {
            for (int i = 0; i < 5; i++)
            {
                string before = result;
                result = DangerousBlocks.Replace(result, "");
                result = DangerousTags.Replace(result, "");
                result = EventAttributes.Replace(result, "");
                result = DangerousUrls.Replace(result, "$1\"#\"");
                result = StyleExpressions.Replace(result, "");

                if (result == before)
                {
                    break;
                }
            }
        }
        catch (RegexMatchTimeoutException)
        {
            return System.Net.WebUtility.HtmlEncode(html);
        }

        return result;
    }

    public static string ToPlainText(string? html, int maxLength = 200)
    {
        if (string.IsNullOrEmpty(html))
        {
            return string.Empty;
        }

        string text = Regex.Replace(html, "<[^>]*>", " ", Options, Timeout);
        text = System.Net.WebUtility.HtmlDecode(text);
        text = Regex.Replace(text, @"\s+", " ").Trim();
        return text.Length > maxLength ? text[..maxLength].TrimEnd() + "…" : text;
    }
}
