namespace ServerOris.ORM.Tests;

[TestClass]
public class OrmContextIntegrationTests
{
    private static string? ConnectionString => Environment.GetEnvironmentVariable("ORIS_TEST_DB");

    [TestMethod]
    public async Task Crud_Users_WorksOnRealDatabase()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
        {
            Assert.Inconclusive("Задайте ORIS_TEST_DB, чтобы проверить на настоящей базе.");
        }

        var orm = new OrmContext(ConnectionString);
        string email = Guid.NewGuid().ToString("N") + "@test.local";

        Assert.AreEqual(1, await orm.InsertAsync("Users", new TestUser { Name = "Test", Email = email, Age = 30 }));

        TestUser user = (await orm.GetAllAsync<TestUser>("Users")).Single(u => u.Email == email);

        Assert.AreEqual(1, await orm.UpdateAsync("Users", user.Id, new TestUser { Name = "Changed", Email = email, Age = 31 }));

        TestUser? changed = await orm.GetByIdAsync<TestUser>("Users", user.Id);
        Assert.AreEqual("Changed", changed!.Name);
        Assert.AreEqual(31, changed.Age);

        Assert.AreEqual(1, await orm.DeleteAsync("Users", user.Id));
        Assert.AreEqual(0, await orm.DeleteAsync("Users", user.Id));
        Assert.IsNull(await orm.GetByIdAsync<TestUser>("Users", user.Id));
    }

    [TestMethod]
    public async Task Crud_Products_WorksOnRealDatabase()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
        {
            Assert.Inconclusive("Задайте ORIS_TEST_DB, чтобы проверить на настоящей базе.");
        }

        var orm = new OrmContext(ConnectionString);
        string name = "Test " + Guid.NewGuid().ToString("N");

        Assert.AreEqual(1, await orm.InsertAsync("Products", new Product { Name = name, Price = 15.25m }));

        Product product = (await orm.GetAllAsync<Product>("Products")).Single(p => p.Name == name);
        Assert.AreEqual(15.25m, product.Price);

        Assert.AreEqual(1, await orm.UpdateAsync("Products", product.Id, new Product { Name = name, Price = 20m }));
        Assert.AreEqual(20m, (await orm.GetByIdAsync<Product>("Products", product.Id))!.Price);

        Assert.AreEqual(1, await orm.DeleteAsync("Products", product.Id));
    }

    public class Product
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal Price { get; set; }
    }
}
