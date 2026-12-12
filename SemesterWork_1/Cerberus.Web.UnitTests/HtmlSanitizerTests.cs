using Cerberus.Web.Services;

namespace Cerberus.Web.UnitTests;

[TestClass]
public class HtmlSanitizerTests
{
    [TestMethod]
    [DataRow("<p>Текст <b>жирный</b> <a href=\"/rules/list\">ссылка</a></p>")]
    [DataRow("<ul><li>один</li><li>два</li></ul>")]
    [DataRow("<h2>Заголовок</h2><blockquote>цитата</blockquote>")]
    public void SafeHtml_IsKept(string html)
    {
        Assert.AreEqual(html, HtmlSanitizer.Sanitize(html));
    }

    [TestMethod]
    [DataRow("<script>alert(1)</script>")]
    [DataRow("<SCRIPT src=//evil.js></SCRIPT>")]
    [DataRow("<scr<script>ipt>alert(1)</script>")]
    [DataRow("<iframe src=\"//evil\"></iframe>")]
    [DataRow("<style>body{display:none}</style>")]
    [DataRow("<svg onload=alert(1)>")]
    [DataRow("<object data=x></object><embed src=x>")]
    public void DangerousTags_AreRemoved(string html)
    {
        string result = HtmlSanitizer.Sanitize("<p>до</p>" + html + "<p>после</p>");

        Assert.DoesNotContain("<script", result, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<iframe", result, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<style", result, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<svg", result, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<object", result, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<embed", result, StringComparison.OrdinalIgnoreCase);
        Assert.StartsWith("<p>до</p>", result);
        Assert.EndsWith("<p>после</p>", result);
    }

    [TestMethod]
    [DataRow("<p onclick=\"alert(1)\">x</p>")]
    [DataRow("<img src=x onerror=alert(1)>")]
    [DataRow("<p ONMOUSEOVER='alert(1)'>x</p>")]
    [DataRow("<a href=\"#\"\nonfocus=alert(1)>x</a>")]
    public void EventAttributes_AreRemoved(string html)
    {
        Assert.DoesNotMatchRegex(new System.Text.RegularExpressions.Regex(@"\son\w+\s*=", System.Text.RegularExpressions.RegexOptions.IgnoreCase), HtmlSanitizer.Sanitize(html));
    }

    [TestMethod]
    [DataRow("<a href=\"javascript:alert(1)\">x</a>")]
    [DataRow("<a href='JavaScript:alert(1)'>x</a>")]
    [DataRow("<a href=javascript:alert(1)>x</a>")]
    [DataRow("<img src=\"data:text/html;base64,xx\">")]
    public void DangerousUrls_AreNeutralized(string html)
    {
        string result = HtmlSanitizer.Sanitize(html);

        Assert.DoesNotContain("javascript:", result, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("data:", result, StringComparison.OrdinalIgnoreCase);
    }

    [TestMethod]
    public void Null_ReturnsEmpty()
    {
        Assert.AreEqual("", HtmlSanitizer.Sanitize(null));
    }

    [TestMethod]
    public void ToPlainText_StripsTagsAndTruncates()
    {
        Assert.AreEqual("Привет мир", HtmlSanitizer.ToPlainText("<p>Привет</p><p>мир</p>"));
        Assert.AreEqual("", HtmlSanitizer.ToPlainText("<p><br></p>"));
        Assert.AreEqual("abc…", HtmlSanitizer.ToPlainText("<b>abcdef</b>", 3));
    }
}
