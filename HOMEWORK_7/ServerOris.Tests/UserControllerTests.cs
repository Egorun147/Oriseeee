using ServerOris.Controllers;
using ServerOris.Framework.Results;
using ServerOris.Models;

namespace ServerOris.Tests;

[TestClass]
public class UserControllerTests
{
    [TestMethod]
    public async Task List_ShowsUsersFromOrm()
    {
        var orm = new FakeOrmContext();
        await orm.InsertAsync("Users", new User { Id = 1, Name = "Alex", Email = "alex@example.com", Age = 20 });
        await orm.InsertAsync("Users", new User { Id = 2, Name = "<b>Maria</b>", Email = "maria@example.com", Age = 21 });
        var controller = new UserController(orm);

        var result = (PageResult)await controller.List();

        Assert.Contains("Alex — alex@example.com, возраст: 20", result.Html);
        Assert.Contains("&lt;b&gt;Maria&lt;/b&gt;", result.Html);
        Assert.DoesNotContain("<b>Maria</b>", result.Html);
        Assert.Contains("GetAll Users", orm.Calls);
    }

    [TestMethod]
    public async Task Create_AddsUserAndRedirects()
    {
        var orm = new FakeOrmContext();
        var controller = new UserController(orm);

        var result = (RedirectResult)await controller.Create("Oleg", "oleg@example.com", 22);

        Assert.AreEqual("/user/list", result.Location);
        var user = (User)orm.Tables["Users"].Single();
        Assert.AreEqual("Oleg", user.Name);
        Assert.AreEqual(22, user.Age);
    }

    [TestMethod]
    public async Task Delete_RemovesUser()
    {
        var orm = new FakeOrmContext();
        await orm.InsertAsync("Users", new User { Id = 3, Name = "Ivan" });
        var controller = new UserController(orm);

        await controller.Delete(3);

        Assert.IsEmpty(orm.Tables["Users"]);
    }

    [TestMethod]
    public async Task Info_ReturnsJsonOfUser()
    {
        var orm = new FakeOrmContext();
        await orm.InsertAsync("Users", new User { Id = 7, Name = "Ivan", Email = "ivan@example.com", Age = 19 });
        var controller = new UserController(orm);

        var result = (JsonResult)await controller.Info(7);

        Assert.Contains("\"Name\":\"Ivan\"", result.ToJson());
    }
}
