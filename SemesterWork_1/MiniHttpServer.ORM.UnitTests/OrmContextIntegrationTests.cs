namespace MiniHttpServer.ORM.UnitTests;

[TestClass]
public class OrmContextIntegrationTests
{
    private static string? ConnectionString => Environment.GetEnvironmentVariable("ORIS_TEST_DB");

    [TestMethod]
    public async Task Crud_Expansions_WorksOnRealDatabase()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
        {
            Assert.Inconclusive("Задайте ORIS_TEST_DB (база cerberusdb), чтобы проверить на настоящей базе.");
        }

        var orm = new OrmContext(ConnectionString);
        string name = "Test " + Guid.NewGuid().ToString("N")[..8];

        int id = await orm.InsertAndGetIdAsync("Expansions", new TestExpansion { Name = name, Year = 2020, Description = "x" });
        Assert.IsGreaterThan(0, id);

        IReadOnlyList<TestExpansion> found = await orm.FindAsync<TestExpansion>("Expansions", "Name", name);
        Assert.HasCount(1, found);

        IReadOnlyList<TestExpansion> searched = await orm.SearchAsync<TestExpansion>("Expansions", new[] { "Name" }, name[5..].ToUpperInvariant());
        Assert.HasCount(1, searched);

        Assert.AreEqual(1, await orm.UpdateAsync("Expansions", id, new TestExpansion { Name = name, Year = 2021, Description = "y" }));
        Assert.AreEqual(2021, (await orm.GetByIdAsync<TestExpansion>("Expansions", id))!.Year);

        Assert.AreEqual(1, await orm.DeleteAsync("Expansions", id));
        Assert.IsNull(await orm.GetByIdAsync<TestExpansion>("Expansions", id));
    }
}
