using System.Reflection;
using ServerOris.Framework.Attributes;
using ServerOris.Framework.Handlers;
using ServerOris.Services.Authentication;

namespace ServerOris.Tests;

[TestClass]
public sealed class AuthenticationTests
{
    [TestMethod]
    public void CreateSession_ReturnsNotEmptyId()
    {
        var service = new UserSessionService();

        string sessionId = service.CreateSession(1);

        Assert.IsFalse(string.IsNullOrWhiteSpace(sessionId));
    }

    [TestMethod]
    public void GetUserId_ValidSession_ReturnsUser()
    {
        var service = new UserSessionService();
        string sessionId = service.CreateSession(7);

        Assert.AreEqual(7, service.GetUserId(sessionId));
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("unknown")]
    public void GetUserId_MissingSession_ReturnsNull(string? sessionId)
    {
        var service = new UserSessionService();

        Assert.IsNull(service.GetUserId(sessionId));
    }

    [TestMethod]
    public void GetUserId_ExpiredSession_ReturnsNull()
    {
        var service = new UserSessionService(TimeSpan.FromSeconds(-1));
        string sessionId = service.CreateSession(1);

        Assert.IsNull(service.GetUserId(sessionId));
    }

    [TestMethod]
    public void RemoveSession_SessionNoLongerWorks()
    {
        var service = new UserSessionService();
        string sessionId = service.CreateSession(1);

        service.RemoveSession(sessionId);

        Assert.IsNull(service.GetUserId(sessionId));
    }

    [TestMethod]
    public void CreateSession_ManyTimes_IdsAreUnique()
    {
        var service = new UserSessionService();
        var ids = new HashSet<string>();

        for (int i = 0; i < 100; i++)
        {
            ids.Add(service.CreateSession(1));
        }

        Assert.AreEqual(100, ids.Count);
    }

    [TestMethod]
    public void IsAuthorized_WithoutAttribute_AllowsWithoutSession()
    {
        var handler = new ControllerHandler(new UserSessionService());

        Assert.IsTrue(handler.IsAuthorized(typeof(TestController), Method(nameof(TestController.Open)), null));
    }

    [TestMethod]
    public void IsAuthorized_WithAttribute_RequiresSession()
    {
        var handler = new ControllerHandler(new UserSessionService());

        Assert.IsFalse(handler.IsAuthorized(typeof(TestController), Method(nameof(TestController.Secret)), null));
    }

    [TestMethod]
    public void IsAuthorized_ValidSession_Allows()
    {
        var service = new UserSessionService();
        var handler = new ControllerHandler(service);
        string sessionId = service.CreateSession(1);

        Assert.IsTrue(handler.IsAuthorized(typeof(TestController), Method(nameof(TestController.Secret)), sessionId));
    }

    [TestMethod]
    public void IsAuthorized_UnknownSession_Denies()
    {
        var handler = new ControllerHandler(new UserSessionService());

        Assert.IsFalse(handler.IsAuthorized(typeof(TestController), Method(nameof(TestController.Secret)), "fake"));
    }

    [TestMethod]
    public void IsAuthorized_AttributeOnClass_RequiresSession()
    {
        var handler = new ControllerHandler(new UserSessionService());
        MethodInfo method = typeof(SecretController).GetMethod(nameof(SecretController.Any))!;

        Assert.IsFalse(handler.IsAuthorized(typeof(SecretController), method, null));
    }

    private static MethodInfo Method(string name)
    {
        return typeof(TestController).GetMethod(name)!;
    }

    private class TestController
    {
        public void Open()
        {
        }

        [Authorize]
        public void Secret()
        {
        }
    }

    [Authorize]
    private class SecretController
    {
        public void Any()
        {
        }
    }
}
