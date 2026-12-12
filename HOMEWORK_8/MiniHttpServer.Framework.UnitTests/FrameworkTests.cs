using System.Collections.Specialized;
using System.Net;
using MiniTemplateEngine;
using ServerOris.Framework.Attributes;
using ServerOris.Framework.Handlers;
using ServerOris.Framework.Results;

namespace MiniHttpServer.Framework.UnitTests;

[TestClass]
public sealed class FrameworkTests
{
    [TestMethod]
    [DataRow("main.HTML", "text/html; charset=utf-8")]
    [DataRow("photo.webp", "image/webp")]
    [DataRow("settings.json", null)]
    public void GetMimeType_SupportedFilesReturnContentType(string path, string? expected)
    {
        string? actual = StaticFileHandler.GetMimeType(path);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    public void FindController_MatchesOnlyRouteAttribute()
    {
        var assembly = typeof(DemoController).Assembly;

        Type? found = RouteResolver.FindController(assembly, "demo");
        Type? missing = RouteResolver.FindController(assembly, "missing");

        Assert.AreEqual(typeof(DemoController), found);
        Assert.IsNull(missing);
    }

    [TestMethod]
    [DataRow("GET", "Show")]
    [DataRow("POST", "Save")]
    [DataRow("PUT", null)]
    public void FindMethod_SelectsVerbAttribute(string verb, string? expected)
    {
        Type controller = typeof(DemoController);

        var method = RouteResolver.FindMethod(controller, "item", verb);

        Assert.AreEqual(expected, method?.Name);
    }

    [TestMethod]
    public void Parse_CombinesQueryAndDecodedForm()
    {
        var query = new NameValueCollection { ["name"] = "old", ["count"] = "12" };
        const string body = "name=Anna+Smith&amount=2.5";

        var values = RequestParameters.Parse(query, body);

        Assert.AreEqual("Anna Smith", values["name"]);
        Assert.AreEqual("12", values["count"]);
        Assert.AreEqual("2.5", values["amount"]);
    }

    [TestMethod]
    public void BuildArguments_ConvertsStringsIntoMethodParameterTypes()
    {
        var method = typeof(DemoController).GetMethod(nameof(DemoController.Save))!;
        var values = new Dictionary<string, string> { ["count"] = "12", ["amount"] = "2.5" };

        object?[] arguments = RequestParameters.BuildArguments(method, values);

        CollectionAssert.AreEqual(new object?[] { 12, 2.5m, null }, arguments);
    }

    [TestMethod]
    public void BuildArguments_RejectsInvalidNumber()
    {
        var method = typeof(DemoController).GetMethod(nameof(DemoController.Show))!;
        var values = new Dictionary<string, string> { ["count"] = "не число" };

        Assert.ThrowsExactly<FormatException>(() => RequestParameters.BuildArguments(method, values));
    }

    [TestMethod]
    public void HtmlAndJsonResults_KeepContentTypeAndStatus()
    {
        const string html = "<b>Привет</b>";
        var model = new { Text = "Привет" };

        var htmlResult = new HtmlResult(html, 400);
        var jsonResult = new JsonResult(model);

        Assert.AreEqual(html, htmlResult.Html);
        Assert.AreEqual(400, htmlResult.StatusCode);
        Assert.AreEqual("{\"Text\":\"Привет\"}", jsonResult.ToJson());
    }

    [TestMethod]
    public void PageResult_UsesProvidedRenderer()
    {
        var renderer = new FakeRenderer();
        var model = new { Title = "Проба" };

        var page = new PageResult(renderer, "demo.html", model);

        Assert.AreEqual("demo.html", renderer.ReceivedPath);
        Assert.AreSame(model, renderer.ReceivedModel);
        Assert.AreEqual("<h1>Проба</h1>", page.Html);
    }

    [TestMethod]
    public async Task ForwardAsync_CallsNextHandler()
    {
        var next = new RecordingHandler();
        var first = new ForwardingHandler { Succesor = next };

        await first.HandleRequest(null!);

        Assert.IsTrue(next.Called);
    }

    [HttpController("demo")]
    public sealed class DemoController
    {
        [Get("item")]
        public void Show(int count) { }

        [Post("item")]
        public void Save(int count, decimal amount, int? optional) { }
    }

    private sealed class ForwardingHandler : Handler
    {
        public override Task HandleRequest(HttpListenerContext context)
        {
            return ForwardAsync(context);
        }
    }

    private sealed class RecordingHandler : Handler
    {
        public bool Called { get; private set; }

        public override Task HandleRequest(HttpListenerContext context)
        {
            Called = true;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeRenderer : IHtmlTemplateRenderer
    {
        public string? ReceivedPath { get; private set; }
        public object? ReceivedModel { get; private set; }

        public string RenderFromFile(string filePath, object dataModel)
        {
            ReceivedPath = filePath;
            ReceivedModel = dataModel;
            return "<h1>Проба</h1>";
        }

        public string RenderFromString(string htmlTemplate, object dataModel)
        {
            throw new NotSupportedException();
        }

        public string RenderToFile(string inputFilePath, string outputFilePath, object dataModel)
        {
            throw new NotSupportedException();
        }
    }
}
