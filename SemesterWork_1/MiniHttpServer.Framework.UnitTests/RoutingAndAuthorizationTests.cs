using System.Reflection;
using MiniHttpServer.Framework.Authentication;
using MiniHttpServer.Framework.Configuration;
using MiniHttpServer.Framework.DependencyInjection;
using MiniHttpServer.Framework.Errors;
using MiniHttpServer.Framework.Handlers;
using MiniHttpServer.Framework.Results;

namespace MiniHttpServer.Framework.UnitTests;

[TestClass]
public class RoutingAndAuthorizationTests
{
    private static readonly UserSession User = new(1, "student", "user", DateTimeOffset.UtcNow.AddHours(1));
    private static readonly UserSession Admin = new(2, "admin", "admin", DateTimeOffset.UtcNow.AddHours(1));

    [TestMethod]
    [DataRow("/", "home", "index")]
    [DataRow("", "home", "index")]
    [DataRow("/admin", "admin", "index")]
    [DataRow("/admin/", "admin", "index")]
    [DataRow("/cards/view", "cards", "view")]
    [DataRow("//cards//list//", "cards", "list")]
    public void ParseRoute_ValidPaths(string path, string controller, string action)
    {
        var route = ControllerHandler.ParseRoute(path);

        Assert.IsNotNull(route);
        Assert.AreEqual(controller, route.Value.Controller);
        Assert.AreEqual(action, route.Value.Action);
    }

    [TestMethod]
    public void ParseRoute_TooDeep_ReturnsNull()
    {
        Assert.IsNull(ControllerHandler.ParseRoute("/a/b/c"));
    }

    [TestMethod]
    public void CheckAccess_NoAttribute_Allowed()
    {
        Assert.AreEqual(AccessResult.Allowed, ControllerHandler.CheckAccess(typeof(TestController), Method<TestController>("Hello"), null));
    }

    [TestMethod]
    public void CheckAccess_AuthorizeWithoutSession_Unauthenticated()
    {
        Assert.AreEqual(AccessResult.Unauthenticated, ControllerHandler.CheckAccess(typeof(SecureController), Method<SecureController>("Profile"), null));
    }

    [TestMethod]
    public void CheckAccess_AuthorizeWithSession_Allowed()
    {
        Assert.AreEqual(AccessResult.Allowed, ControllerHandler.CheckAccess(typeof(SecureController), Method<SecureController>("Profile"), User));
    }

    [TestMethod]
    public void CheckAccess_MethodRole_UserForbidden_AdminAllowed()
    {
        MethodInfo method = Method<SecureController>("AdminOnly");

        Assert.AreEqual(AccessResult.Unauthenticated, ControllerHandler.CheckAccess(typeof(SecureController), method, null));
        Assert.AreEqual(AccessResult.Forbidden, ControllerHandler.CheckAccess(typeof(SecureController), method, User));
        Assert.AreEqual(AccessResult.Allowed, ControllerHandler.CheckAccess(typeof(SecureController), method, Admin));
    }

    [TestMethod]
    public void CheckAccess_ClassRole_AppliesToAllMethods()
    {
        MethodInfo method = Method<PanelController>("Index");

        Assert.AreEqual(AccessResult.Forbidden, ControllerHandler.CheckAccess(typeof(PanelController), method, User));
        Assert.AreEqual(AccessResult.Allowed, ControllerHandler.CheckAccess(typeof(PanelController), method, Admin));
    }

    [TestMethod]
    public void MapException_ChoosesStatusCodes()
    {
        Assert.AreEqual(404, ((ErrorResult)ControllerHandler.MapException(HttpException.NotFound())).StatusCode);
        Assert.AreEqual(403, ((ErrorResult)ControllerHandler.MapException(HttpException.Forbidden())).StatusCode);
        Assert.AreEqual(503, ((ErrorResult)ControllerHandler.MapException(new TimeoutException())).StatusCode);
        Assert.AreEqual(500, ((ErrorResult)ControllerHandler.MapException(new NullReferenceException())).StatusCode);
    }

    [TestMethod]
    public void MapException_InternalErrorDoesNotLeakMessage()
    {
        var result = (ErrorResult)ControllerHandler.MapException(new InvalidOperationException("пароль от базы"));

        Assert.DoesNotContain("пароль от базы", result.Content);
        Assert.Contains("На главную", result.Content);
    }

    [TestMethod]
    public void ErrorPage_EncodesMessage()
    {
        string html = ErrorPage.Render(400, "<script>alert(1)</script>");

        Assert.DoesNotContain("<script>", html);
        Assert.Contains("&lt;script&gt;", html);
        Assert.Contains("400", html);
    }

    [TestMethod]
    public void ConvertValue_Bool_AcceptsCheckboxValues()
    {
        Assert.IsTrue((bool)ControllerHandler.ConvertValue("on", typeof(bool))!);
        Assert.IsFalse((bool)ControllerHandler.ConvertValue(null, typeof(bool))!);
        Assert.Throws<FormatException>(() => ControllerHandler.ConvertValue("maybe", typeof(bool)));
    }

    [TestMethod]
    public void ConvertValue_Overflow_Throws()
    {
        Assert.Throws<OverflowException>(() => ControllerHandler.ConvertValue("99999999999", typeof(int)));
    }

    [TestMethod]
    public void Sessions_CreateGetRemove()
    {
        var sessions = new InMemorySessionService();
        string id = sessions.CreateSession(5, "egor", "admin");

        UserSession? session = sessions.GetSession(id);
        Assert.IsNotNull(session);
        Assert.AreEqual(5, session.UserId);
        Assert.IsTrue(session.IsInRole("ADMIN"));

        sessions.RemoveSession(id);
        Assert.IsNull(sessions.GetSession(id));
        Assert.IsNull(sessions.GetSession(null));
        Assert.IsNull(sessions.GetSession("fake"));
    }

    [TestMethod]
    public void Sessions_Expired_ReturnsNull()
    {
        var sessions = new InMemorySessionService(TimeSpan.FromSeconds(-1));

        Assert.IsNull(sessions.GetSession(sessions.CreateSession(1, "a", "user")));
    }

    [TestMethod]
    public void PasswordHasher_HashAndVerify()
    {
        var hasher = new Pbkdf2PasswordHasher();
        string hash = hasher.Hash("test123");

        Assert.StartsWith("PBKDF2$", hash);
        Assert.AreNotEqual(hash, hasher.Hash("test123"));
        Assert.IsTrue(hasher.Verify("test123", hash));
        Assert.IsFalse(hasher.Verify("test124", hash));
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("plain")]
    [DataRow("PBKDF2$x$y$z")]
    [DataRow("PBKDF2$100$!!!$???")]
    public void PasswordHasher_BrokenHash_ReturnsFalse(string? hash)
    {
        Assert.IsFalse(new Pbkdf2PasswordHasher().Verify("test123", hash));
    }

    [TestMethod]
    public void PasswordHasher_VerifiesSeedHashFromInitSql()
    {
        const string seed = "PBKDF2$100000$7E9dXtZu7gFgYfEKl9EowQ==$JU97hwRCdIiesY6tKyd6KoUjyt0/OkE7xkccXXpQ22M=";

        Assert.IsTrue(new Pbkdf2PasswordHasher().Verify("test123", seed));
    }

    [TestMethod]
    public void ServiceContainer_UsesRegisteredFactory()
    {
        var container = new ServiceContainer();
        container.Register(() => new DiController(new Greeter()));

        var controller = (DiController)container.CreateController(typeof(DiController));

        Assert.AreEqual("Привет, Егор", controller.Greet("Егор"));
    }

    [TestMethod]
    public void ServiceContainer_CreatesNewControllerForEachRequest()
    {
        var container = new ServiceContainer();
        var greeter = new Greeter();
        container.Register(() => new DiController(greeter));

        object first = container.CreateController(typeof(DiController));
        object second = container.CreateController(typeof(DiController));

        Assert.AreNotSame(first, second);
    }

    [TestMethod]
    public void ServiceContainer_MissingFactory_Throws()
    {
        var container = new ServiceContainer();
        Assert.ThrowsExactly<InvalidOperationException>(() => container.CreateController(typeof(DiController)));
    }

    [TestMethod]
    public void Settings_EnvironmentOverridesFile()
    {
        var settings = new Settings { ConnectionString = "file" };
        var env = new Dictionary<string, string?>
        {
            ["ConnectionStrings__Default"] = "Host=postgres",
            ["Server__Host"] = "+",
            ["Server__Port"] = "8080"
        };

        settings.ApplyEnvironment(name => env.GetValueOrDefault(name));

        Assert.AreEqual("Host=postgres", settings.ConnectionString);
        Assert.AreEqual("http://+:8080/", settings.BuildUrlPrefix());
    }

    private static MethodInfo Method<T>(string name) => typeof(T).GetMethod(name)!;
}
