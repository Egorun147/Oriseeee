using System.Net;
using System.Net.Sockets;
using System.Text;

namespace ServerOris.Tests;

[TestClass]
public sealed class HttpServerTests
{
    private HttpServer? server;
    private HttpClient? client;
    private Task? listeningTask;

    [TestInitialize]
    public void StartServer()
    {
        string loginFile = StaticFile("login.html");
        Assert.IsTrue(File.Exists(loginFile), $"Не скопирован файл сайта: {loginFile}");

        var portProbe = new TcpListener(IPAddress.Loopback, 0);
        portProbe.Start();
        int port;
        try
        {
            port = ((IPEndPoint)portProbe.LocalEndpoint).Port;
        }
        finally
        {
            portProbe.Stop();
        }

        string address = $"http://127.0.0.1:{port}/";
        server = new HttpServer(address);
        server.Start();
        listeningTask = server.ListenAsync();
        client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false })
        {
            BaseAddress = new Uri(address),
            Timeout = TimeSpan.FromSeconds(5)
        };
    }

    [TestCleanup]
    public async Task StopServer()
    {
        client?.Dispose();
        server?.Stop();
        if (listeningTask != null)
        {
            await listeningTask.WaitAsync(TimeSpan.FromSeconds(5));
        }
    }

    [TestMethod]
    [DataRow("/", "login.html")]
    [DataRow("/login", "login.html")]
    [DataRow("/login.html", "login.html")]
    [DataRow("/auth/login", "login.html")]
    [DataRow("/register.html", "register.html")]
    [DataRow("/forget.html", "forget.html")]
    public async Task GetHtmlPage_ReturnsExpectedDocument(string route, string fileName)
    {
        string expected = await File.ReadAllTextAsync(StaticFile(fileName));
        using HttpResponseMessage response = await client!.GetAsync(route);
        string html = await response.Content.ReadAsStringAsync();
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.AreEqual("utf-8", response.Content.Headers.ContentType?.CharSet);
        Assert.AreEqual(expected, html);
        Assert.AreEqual((long)Encoding.UTF8.GetByteCount(expected), response.Content.Headers.ContentLength);
    }

    [TestMethod]
    [DataRow("/style.css", "style.css", "text/css")]
    [DataRow("/image/logo.png", "image/logo.png", "image/png")]
    [DataRow("/image/bg.jpg", "image/bg.jpg", "image/jpeg")]
    public async Task GetStaticAsset_ReturnsUnchangedBytesAndContentType(
        string route, string fileName, string contentType)
    {
        byte[] expected = await File.ReadAllBytesAsync(StaticFile(fileName));
        using HttpResponseMessage response = await client!.GetAsync(route);
        byte[] actual = await response.Content.ReadAsByteArrayAsync();

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual(contentType, response.Content.Headers.ContentType?.MediaType);
        Assert.AreEqual((long)expected.Length, response.Content.Headers.ContentLength);
        CollectionAssert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow("/login.html", "login.html", "text/html")]
    [DataRow("/style.css", "style.css", "text/css")]
    [DataRow("/image/logo.png", "image/logo.png", "image/png")]
    public async Task HeadStaticFile_ReturnsHeadersWithoutResponseBody(
        string route, string fileName, string contentType)
    {
        long expectedLength = new FileInfo(StaticFile(fileName)).Length;
        using var request = new HttpRequestMessage(HttpMethod.Head, route);
        using HttpResponseMessage response = await client!.SendAsync(request);
        byte[] body = await response.Content.ReadAsByteArrayAsync();

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual(contentType, response.Content.Headers.ContentType?.MediaType);
        Assert.AreEqual(expectedLength, response.Content.Headers.ContentLength);
        Assert.IsEmpty(body);
    }

    [TestMethod]
    [DataRow("/missing.html")]
    [DataRow("/image/missing.png")]
    [DataRow("/unknown/action")]
    [DataRow("/auth/missing")]
    [DataRow("/auth")]
    [DataRow("/auth/login/extra")]
    [DataRow("/Settings.json")]
    public async Task GetUnknownResource_ReturnsNotFound(string route)
    {
        using HttpResponseMessage response = await client!.GetAsync(route);

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
        Assert.AreEqual(string.Empty, await response.Content.ReadAsStringAsync());
    }

    [TestMethod]
    public async Task GetFileOutsideStaticDirectory_IsRejected()
    {
        using HttpResponseMessage response = await client!.GetAsync("/..%5cSettings.json");

        Assert.IsTrue(response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.NotFound,
            $"Запрос за пределы static не должен выдавать файл: {response.StatusCode}");
    }

    [TestMethod]
    public async Task PutControllerAction_ReturnsNotFound()
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, "/auth/login");
        using HttpResponseMessage response = await client!.SendAsync(request);

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    [TestMethod]
    public async Task PostLogin_DecodesFormValuesAndRedirectsToLogin()
    {
        const string email = "иван+tag@example.test";
        const string fakePassword = "only=a+test value";
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["email"] = email,
            ["password"] = fakePassword
        });
        TextWriter originalOutput = Console.Out;
        using var capturedOutput = new StringWriter();
        Console.SetOut(capturedOutput);
        HttpResponseMessage response;
        try
        {
            response = await client!.PostAsync("/auth/login", form);
        }
        finally
        {
            Console.SetOut(originalOutput);
        }

        using (response)
        {
            Assert.AreEqual(HttpStatusCode.SeeOther, response.StatusCode);
            Assert.AreEqual("/auth/login", response.Headers.Location?.OriginalString);
            Assert.AreEqual(string.Empty, await response.Content.ReadAsStringAsync());
        }
        StringAssert.Contains(capturedOutput.ToString(), "login: " + email);
        StringAssert.Contains(capturedOutput.ToString(), "password: " + fakePassword);
    }

    [TestMethod]
    public async Task PostLogin_IgnoresMalformedFieldAndDecodesPlusAsSpace()
    {
        using var form = new StringContent(
            "broken-field&email=first+last%40example.test&password=test%3Dvalue",
            Encoding.UTF8, "application/x-www-form-urlencoded");
        TextWriter originalOutput = Console.Out;
        using var capturedOutput = new StringWriter();
        Console.SetOut(capturedOutput);
        HttpResponseMessage response;
        try
        {
            response = await client!.PostAsync("/auth/login", form);
        }
        finally
        {
            Console.SetOut(originalOutput);
        }

        using (response)
        {
            Assert.AreEqual(HttpStatusCode.SeeOther, response.StatusCode);
            Assert.AreEqual("/auth/login", response.Headers.Location?.OriginalString);
        }
        StringAssert.Contains(capturedOutput.ToString(), "login: first last@example.test");
        StringAssert.Contains(capturedOutput.ToString(), "password: test=value");
    }

    [TestMethod]
    [DataRow("/home-work/send")]
    [DataRow("/home-work/send?to=%40%40%40")]
    public async Task GetHomeworkWithInvalidRecipient_ReturnsValidationPage(string route)
    {
        using HttpResponseMessage response = await client!.GetAsync(route);
        string body = await response.Content.ReadAsStringAsync();

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.AreEqual("Укажи корректную почту через ?to=адрес", body);
    }

    [TestMethod]
    public async Task GetHomeworkInfo_ReturnsJson()
    {
        using HttpResponseMessage response = await client!.GetAsync("/home-work/info");
        string body = await response.Content.ReadAsStringAsync();

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual("application/json", response.Content.Headers.ContentType?.MediaType);
        StringAssert.Contains(body, "\"group\":\"11-541\"");
    }

    [TestMethod]
    public async Task PostUnknownAction_ReturnsNotFound()
    {
        using var form = new StringContent("", Encoding.UTF8, "application/x-www-form-urlencoded");
        using HttpResponseMessage response = await client!.PostAsync("/auth/missing", form);

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static string StaticFile(string fileName)
    {
        return Path.Combine(AppContext.BaseDirectory, "static", fileName);
    }
}
