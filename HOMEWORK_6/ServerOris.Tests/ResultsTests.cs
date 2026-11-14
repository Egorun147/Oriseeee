using ServerOris.Controllers;
using ServerOris.Framework.Results;
using ServerOris.Services;

namespace ServerOris.Tests;

[TestClass]
public sealed class ResultsTests
{
    [TestMethod]
    public void HtmlResult_KeepsHtmlAndStatus()
    {
        var result = new HtmlResult("<h1>Привет</h1>", 201);

        Assert.AreEqual("<h1>Привет</h1>", result.Html);
        Assert.AreEqual(201, result.StatusCode);
    }

    [TestMethod]
    public void HtmlResult_DefaultStatusIs200()
    {
        Assert.AreEqual(200, new HtmlResult("").StatusCode);
    }

    [TestMethod]
    public void JsonResult_SerializesObjectWithoutEscapingRussian()
    {
        var result = new JsonResult(new { name = "Егор", age = 19 });

        Assert.AreEqual("{\"name\":\"Егор\",\"age\":19}", result.ToJson());
    }

    [TestMethod]
    public void RedirectResult_KeepsLocation()
    {
        Assert.AreEqual("/auth/login", new RedirectResult("/auth/login").Location);
    }

    [TestMethod]
    public void AuthController_PostLogin_ReturnsRedirect()
    {
        var controller = new AuthController();
        TextWriter originalOutput = Console.Out;
        Console.SetOut(new StringWriter());

        try
        {
            var result = controller.Login("user@example.test", "test");
            Assert.IsInstanceOfType<RedirectResult>(result);
            Assert.AreEqual("/auth/login", ((RedirectResult)result).Location);
        }
        finally
        {
            Console.SetOut(originalOutput);
        }
    }

    [TestMethod]
    public void AuthController_GetLogin_ReturnsLoginPage()
    {
        string expected = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "static", "login.html"));

        var result = (HtmlResult)new AuthController().Login();

        Assert.AreEqual(expected, result.Html);
    }

    [TestMethod]
    [DataRow("student@example.test", true)]
    [DataRow("", false)]
    [DataRow(null, false)]
    [DataRow("@@@", false)]
    public void EmailService_IsValidAddress(string? address, bool expected)
    {
        Assert.AreEqual(expected, new EmailService().IsValidAddress(address));
    }
}
