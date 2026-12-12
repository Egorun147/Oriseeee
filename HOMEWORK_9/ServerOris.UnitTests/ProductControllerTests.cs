using ServerOris.Controllers;
using ServerOris.Framework.Results;
using ServerOris.Models;

namespace ServerOris.Tests;

[TestClass]
public class ProductControllerTests
{
    [TestMethod]
    public async Task List_ShowsProducts()
    {
        var orm = new FakeOrmContext();
        await orm.InsertAsync("Products", new Product { Id = 1, Name = "Мышь", Price = 990.5m });
        var controller = new ProductController(orm);

        var result = (PageResult)await controller.List();

        Assert.Contains("Мышь — 990.5 руб.", result.Html);
    }
}
