using System.Net;
using System.Net.Sockets;
using MiniHttpServer.Framework.Authentication;
using MiniHttpServer.Framework.DependencyInjection;
using MiniHttpServer.Framework.Handlers;

namespace MiniHttpServer.Framework.UnitTests;

[TestClass]
public class HttpServerIntegrationTests
{
    private static HttpServer? server;
    private static Task? listenTask;
    private static HttpClient? client;
    private static InMemorySessionService sessions = new();
    private static string staticFolder = "";

    [ClassInitialize]
    public static void Start(TestContext context)
    {
        int port = FreePort();
        staticFolder = Path.Combine(Path.GetTempPath(), "mhs-static-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(staticFolder, "css"));
        File.WriteAllText(Path.Combine(staticFolder, "css", "site.css"), "body{}");

        var controllers = new ServiceContainer();
        controllers.Register(() => new TestController());
        controllers.Register(() => new TestHomeController());
        controllers.Register(() => new DiController(new Greeter()));
        controllers.Register(() => new SecureController());
        controllers.Register(() => new PanelController());
        var handler = new ControllerHandler(typeof(TestController).Assembly, controllers, sessions);

        server = new HttpServer($"http://localhost:{port}/", handler, staticFolder);
        server.Start();
        listenTask = server.ListenAsync();
        client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false })
        {
            BaseAddress = new Uri($"http://localhost:{port}/"),
            Timeout = TimeSpan.FromSeconds(10)
        };
    }

    [ClassCleanup]
    public static async Task Stop()
    {
        server?.Stop();
        if (listenTask != null) await listenTask;
        client?.Dispose();
        try { Directory.Delete(staticFolder, true); } catch (IOException) { }
    }

    [TestMethod]
    public async Task Root_GoesToHomeIndex()
    {
        HttpResponseMessage response = await client!.GetAsync("/");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual("главная", await response.Content.ReadAsStringAsync());
    }

    [TestMethod]
    public async Task ControllerWithDependency_IsCreatedByContainer()
    {
        Assert.AreEqual("Привет, Егор", await client!.GetStringAsync("/di/greet?name=%D0%95%D0%B3%D0%BE%D1%80"));
    }

    [TestMethod]
    [DataRow("/nothing/here")]
    [DataRow("/test/unknown")]
    [DataRow("/a/b/c/d")]
    [DataRow("/css/missing.css")]
    [DataRow("/css/../../secret.txt")]
    public async Task Unknown_Returns404Html(string url)
    {
        HttpResponseMessage response = await client!.GetAsync(url);

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
        Assert.AreEqual("text/html", response.Content.Headers.ContentType!.MediaType);
        Assert.Contains("На главную", await response.Content.ReadAsStringAsync());
    }

    [TestMethod]
    [DataRow("/test/sum?a=1&b=x")]
    [DataRow("/test/sum?a=1")]
    [DataRow("/test/sum?a=1&b=99999999999")]
    public async Task BadParameters_Return400(string url)
    {
        HttpResponseMessage response = await client!.GetAsync(url);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("На главную", await response.Content.ReadAsStringAsync());
    }

    [TestMethod]
    [DataRow("/test/crash")]
    [DataRow("/test/crash-async")]
    [DataRow("/test/bad-template")]
    public async Task Exceptions_Return500WithoutDetails(string url)
    {
        HttpResponseMessage response = await client!.GetAsync(url);
        string html = await response.Content.ReadAsStringAsync();

        Assert.AreEqual(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.DoesNotContain("секрет", html);
        Assert.Contains("На главную", html);
    }

    [TestMethod]
    public async Task HttpException_UsesItsStatus()
    {
        HttpResponseMessage response = await client!.GetAsync("/test/missing");

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("Нет такой записи", await response.Content.ReadAsStringAsync());
    }

    [TestMethod]
    public async Task Authorize_WithoutSession_RedirectsToLogin()
    {
        HttpResponseMessage response = await client!.GetAsync("/secure/profile");

        Assert.AreEqual(HttpStatusCode.SeeOther, response.StatusCode);
        Assert.AreEqual("/auth/login?returnUrl=%2Fsecure%2Fprofile", response.Headers.Location!.OriginalString);
    }

    [TestMethod]
    public async Task ProtectedPost_WithoutSession_RedirectsToLoginWithoutPostRoute()
    {
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>());

        using HttpResponseMessage response = await client!.PostAsync("/secure/save", form);

        Assert.AreEqual(HttpStatusCode.SeeOther, response.StatusCode);
        Assert.AreEqual("/auth/login", response.Headers.Location!.OriginalString);
    }

    [TestMethod]
    public async Task Authorize_WithSession_Allows()
    {
        string sessionId = sessions.CreateSession(1, "student", "user");

        Assert.AreEqual("Профиль student", await SendWithCookie("/secure/profile", sessionId, HttpStatusCode.OK));
    }

    [TestMethod]
    public async Task Role_WrongRole_Returns403()
    {
        string sessionId = sessions.CreateSession(1, "student", "user");

        string html = await SendWithCookie("/panel", sessionId, HttpStatusCode.Forbidden);
        Assert.Contains("На главную", html);
        await SendWithCookie("/secure/admin", sessionId, HttpStatusCode.Forbidden);
    }

    [TestMethod]
    public async Task Role_Admin_Allows()
    {
        string sessionId = sessions.CreateSession(2, "admin", "admin");

        Assert.AreEqual("панель", await SendWithCookie("/panel", sessionId, HttpStatusCode.OK));
    }

    [TestMethod]
    public async Task FakeCookie_RedirectsToLogin()
    {
        await SendWithCookie("/panel", "forged", HttpStatusCode.SeeOther);
    }

    [TestMethod]
    public async Task PostForm_BindsAndRedirects()
    {
        var content = new StringContent("id=3&name=%D0%9C%D1%8B%D1%88%D1%8C&price=10,5", System.Text.Encoding.UTF8, "application/x-www-form-urlencoded");
        HttpResponseMessage response = await client!.PostAsync("/test/save", content);

        Assert.AreEqual(HttpStatusCode.SeeOther, response.StatusCode);
        Assert.AreEqual("/test/list", response.Headers.Location!.OriginalString);
    }

    [TestMethod]
    public async Task StaticFile_IsServed()
    {
        HttpResponseMessage response = await client!.GetAsync("/css/site.css");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual("text/css", response.Content.Headers.ContentType!.MediaType);
    }

    [TestMethod]
    public async Task ServerSurvivesManyBadRequests()
    {
        string[] urls = { "/test/crash", "/test/sum?a=%%%", "/x/y/z/w", "/test/sum?a=1&b=2", "/%E2%82", "/test/bad-template" };
        var tasks = Enumerable.Range(0, 30).Select(i => client!.GetAsync(urls[i % urls.Length]));

        HttpResponseMessage[] responses = await Task.WhenAll(tasks);

        Assert.IsTrue(responses.All(r => (int)r.StatusCode < 600));
        Assert.AreEqual("3", await client!.GetStringAsync("/test/sum?a=1&b=2"));
    }

    private static async Task<string> SendWithCookie(string url, string sessionId, HttpStatusCode expected)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Add("Cookie", "sessionId=" + sessionId);
        HttpResponseMessage response = await client!.SendAsync(request);
        Assert.AreEqual(expected, response.StatusCode);
        return await response.Content.ReadAsStringAsync();
    }

    private static int FreePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }
}
