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
    [DataRow("/auth/login", "login.html")]
    [DataRow("/register.html", "register.html")]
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
    [DataRow("/unknown/action")]
    [DataRow("/auth/missing")]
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
    public async Task Profile_WithoutCookie_Returns401()
    {
        using HttpResponseMessage response = await client!.GetAsync("/user/profile");

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [TestMethod]
    public async Task Login_WrongPassword_Returns401WithoutCookie()
    {
        using HttpResponseMessage response = await PostLogin("student", "wrong");

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.IsFalse(response.Headers.Contains("Set-Cookie"));
    }

    [TestMethod]
    public async Task LoginProfileLogout_FullScenario()
    {
        using (HttpResponseMessage login = await PostLogin("student", "test123"))
        {
            Assert.AreEqual(HttpStatusCode.OK, login.StatusCode);
            string cookieHeader = string.Join(";", login.Headers.GetValues("Set-Cookie"));
            StringAssert.Contains(cookieHeader, "sessionId=");
            StringAssert.Contains(cookieHeader, "HttpOnly");
            StringAssert.Contains(cookieHeader, "SameSite=Lax");
        }

        using (HttpResponseMessage profile = await client!.GetAsync("/user/profile"))
        {
            Assert.AreEqual(HttpStatusCode.OK, profile.StatusCode);
            StringAssert.Contains(await profile.Content.ReadAsStringAsync(), "Личный кабинет");
        }

        using (HttpResponseMessage logout = await client!.PostAsync("/auth/logout", new StringContent("")))
        {
            Assert.AreEqual(HttpStatusCode.OK, logout.StatusCode);
        }

        using (HttpResponseMessage profile = await client!.GetAsync("/user/profile"))
        {
            Assert.AreEqual(HttpStatusCode.Unauthorized, profile.StatusCode);
        }
    }

    [TestMethod]
    public async Task Profile_WithUnknownSessionId_Returns401()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/user/profile");
        request.Headers.Add("Cookie", "sessionId=unknown");
        using HttpResponseMessage response = await client!.SendAsync(request);

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [TestMethod]
    public async Task Cookie_SetGetDelete()
    {
        using (HttpResponseMessage set = await client!.GetAsync("/cookie/set"))
        {
            Assert.AreEqual(HttpStatusCode.OK, set.StatusCode);
        }

        string value = await client!.GetStringAsync("/cookie/get");
        StringAssert.Contains(value, "HelloWorld");

        using (await client!.GetAsync("/cookie/delete"))
        {
        }

        string afterDelete = await client!.GetStringAsync("/cookie/get");
        StringAssert.Contains(afterDelete, "\"Value\":null");
    }

    [TestMethod]
    public async Task LoginAgain_OldCookieNoLongerAuthorizes()
    {
        using HttpResponseMessage firstLogin = await PostLogin("student", "test123");
        Assert.AreEqual(HttpStatusCode.OK, firstLogin.StatusCode);

        var firstCookies = new CookieContainer();
        foreach (string header in firstLogin.Headers.GetValues("Set-Cookie"))
        {
            firstCookies.SetCookies(client!.BaseAddress!, header);
        }

        string oldId = firstCookies.GetCookies(client!.BaseAddress!)["sessionId"]!.Value;
        using HttpResponseMessage secondLogin = await PostLogin("student", "test123");
        Assert.AreEqual(HttpStatusCode.OK, secondLogin.StatusCode);

        // Отправляем старый ID отдельно от cookie, которую запомнил обычный клиент.
        using var replayClient = new HttpClient(new HttpClientHandler { UseCookies = false, UseProxy = false })
        {
            BaseAddress = client.BaseAddress,
            Timeout = TimeSpan.FromSeconds(5)
        };
        using var request = new HttpRequestMessage(HttpMethod.Get, "/user/profile");
        request.Headers.Add("Cookie", "sessionId=" + oldId);
        using HttpResponseMessage result = await replayClient.SendAsync(request);
        Assert.AreEqual(HttpStatusCode.Unauthorized, result.StatusCode);
    }

    private Task<HttpResponseMessage> PostLogin(string login, string password)
    {
        var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["email"] = login,
            ["password"] = password
        });

        return client!.PostAsync("/auth/login", form);
    }

    [TestMethod]
    [DataRow("/home-work/send")]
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
