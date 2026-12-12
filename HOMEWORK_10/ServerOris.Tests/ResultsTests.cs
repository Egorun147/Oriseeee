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
    public void AuthController_PostLoginWrongPassword_Returns401()
    {
        var result = (JsonResult)new AuthController().Login("student", "wrong");

        Assert.AreEqual(401, result.StatusCode);
        StringAssert.Contains(result.ToJson(), "\"Success\":false");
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
    [DataRow("@@@", false)]
    public void EmailService_IsValidAddress(string? address, bool expected)
    {
        Assert.AreEqual(expected, new EmailService().IsValidAddress(address));
    }
}
