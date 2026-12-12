using System.Reflection;
using MiniHttpServer.Framework.Handlers;
using MiniHttpServer.Framework.Results;

namespace MiniHttpServer.Framework.UnitTests;

[TestClass]
public class ControllerHandlerTests
{
    private static readonly Assembly assembly = typeof(TestController).Assembly;

    [TestMethod]
    public void FindController_ExistingRoute_ReturnsType()
    {
        Assert.AreEqual(typeof(TestController), ControllerHandler.FindController(assembly, "test"));
        Assert.AreEqual(typeof(TestController), ControllerHandler.FindController(assembly, "TEST"));
    }

    [TestMethod]
    public void FindController_UnknownRoute_ReturnsNull()
    {
        Assert.IsNull(ControllerHandler.FindController(assembly, "nothing"));
    }

    [TestMethod]
    public void FindMethod_UsesHttpMethod()
    {
        Assert.AreEqual("Hello", ControllerHandler.FindMethod(typeof(TestController), "GET", "hello")!.Name);
        Assert.AreEqual("Save", ControllerHandler.FindMethod(typeof(TestController), "POST", "save")!.Name);
        Assert.IsNull(ControllerHandler.FindMethod(typeof(TestController), "POST", "hello"));
        Assert.IsNull(ControllerHandler.FindMethod(typeof(TestController), "DELETE", "save"));
    }

    [TestMethod]
    public void BindArguments_ConvertsValuesByParameterName()
    {
        MethodInfo method = typeof(TestController).GetMethod("Save")!;
        var values = ControllerHandler.ParseForm("id=3&name=%D0%9C%D1%8B%D1%88%D1%8C&price=10,5");

        object?[] arguments = ControllerHandler.BindArguments(method, values);

        Assert.AreEqual(3, arguments[0]);
        Assert.AreEqual("Мышь", arguments[1]);
        Assert.AreEqual(10.5m, arguments[2]);
    }

    [TestMethod]
    public void ConvertValue_MissingNumber_Throws()
    {
        Assert.ThrowsExactly<ArgumentException>(() => ControllerHandler.ConvertValue(null, typeof(int)));
        Assert.Throws<FormatException>(() => ControllerHandler.ConvertValue("abc", typeof(int)));
    }

    [TestMethod]
    public void ConvertValue_NullableAndString_AllowEmpty()
    {
        Assert.IsNull(ControllerHandler.ConvertValue("", typeof(int?)));
        Assert.IsNull(ControllerHandler.ConvertValue(null, typeof(string)));
    }

    [TestMethod]
    public async Task ToResultAsync_String_ReturnsPage()
    {
        IHttpResult result = await ControllerHandler.ToResultAsync(new TestController().Hello("Егор"));

        Assert.IsInstanceOfType<PageResult>(result);
        Assert.AreEqual("Привет, Егор", ((PageResult)result).Content);
    }

    [TestMethod]
    public async Task ToResultAsync_Task_ReturnsInnerResult()
    {
        IHttpResult result = await ControllerHandler.ToResultAsync(new TestController().Data());

        Assert.IsInstanceOfType<JsonResult>(result);
        Assert.AreEqual("{\"Id\":1,\"Name\":\"Иван\"}", ((JsonResult)result).Content);
    }

    [TestMethod]
    public async Task ToResultAsync_OtherObject_ReturnsJson()
    {
        IHttpResult result = await ControllerHandler.ToResultAsync(5);

        Assert.AreEqual("5", ((ContentResult)result).Content);
    }

    [TestMethod]
    public void Redirect_ReturnsLocation()
    {
        var result = (RedirectResult)new TestController().Save(1, "a", 1m);

        Assert.AreEqual("/test/list", result.Location);
    }
}
