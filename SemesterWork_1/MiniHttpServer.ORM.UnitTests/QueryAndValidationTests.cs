using MiniHttpServer.ORM.Validation;

namespace MiniHttpServer.ORM.UnitTests;

[TestClass]
public class QueryAndValidationTests
{
    private const string FakeConnectionString = "Host=localhost;Port=1;Database=none;Username=none;Password=none;Timeout=1";

    [TestMethod]
    public void BuildSelectWhere_UsesParametersForValues()
    {
        var conditions = new Dictionary<string, object?> { ["Login"] = "admin'; DROP TABLE \"Users\";--", ["Role"] = "admin" };

        SqlCommandData command = SqlBuilder.BuildSelectWhere("Users", conditions);

        Assert.AreEqual("SELECT * FROM \"Users\" WHERE \"Login\" = @w0 AND \"Role\" = @w1", command.Sql);
        Assert.AreEqual("admin'; DROP TABLE \"Users\";--", command.Parameters["@w0"]);
        Assert.AreEqual("admin", command.Parameters["@w1"]);
    }

    [TestMethod]
    public void BuildSelectWhere_NullValue_UsesIsNull()
    {
        var conditions = new Dictionary<string, object?> { ["ExpansionId"] = null };

        SqlCommandData command = SqlBuilder.BuildSelectWhere("Cards", conditions);

        Assert.AreEqual("SELECT * FROM \"Cards\" WHERE \"ExpansionId\" IS NULL", command.Sql);
        Assert.IsEmpty(command.Parameters);
    }

    [TestMethod]
    public void BuildSelectWhere_WithOrder_AddsOrderBy()
    {
        var conditions = new Dictionary<string, object?> { ["ExpansionId"] = 3 };

        SqlCommandData command = SqlBuilder.BuildSelectWhere("Cards", conditions, "Name", true);

        Assert.AreEqual("SELECT * FROM \"Cards\" WHERE \"ExpansionId\" = @w0 ORDER BY \"Name\" DESC", command.Sql);
        Assert.AreEqual(3, command.Parameters["@w0"]);
    }

    [TestMethod]
    public void BuildSelectWhere_NoConditions_SelectsAll()
    {
        SqlCommandData command = SqlBuilder.BuildSelectWhere("Cards", new Dictionary<string, object?>(), "Name");

        Assert.AreEqual("SELECT * FROM \"Cards\" ORDER BY \"Name\" ASC", command.Sql);
    }

    [TestMethod]
    [DataRow("Name; DROP TABLE x")]
    [DataRow("1abc")]
    public void BuildSelectWhere_BadColumnOrOrder_Throws(string bad)
    {
        Assert.ThrowsExactly<ArgumentException>(() =>
            SqlBuilder.BuildSelectWhere("Cards", new Dictionary<string, object?> { [bad] = 1 }));
        Assert.ThrowsExactly<ArgumentException>(() =>
            SqlBuilder.BuildSelectWhere("Cards", new Dictionary<string, object?>(), bad));
    }

    [TestMethod]
    public void BuildSearch_UsesIlikeWithEscapedPattern()
    {
        SqlCommandData command = SqlBuilder.BuildSearch(
            "Cards",
            new[] { "Name", "SimpleEffect" },
            " 50%_off\\ ",
            new Dictionary<string, object?> { ["Kind"] = "Поддержка" },
            "Name");

        Assert.AreEqual(
            "SELECT * FROM \"Cards\" WHERE (\"Name\" ILIKE @Search OR \"SimpleEffect\" ILIKE @Search) AND \"Kind\" = @w0 ORDER BY \"Name\" ASC",
            command.Sql);
        Assert.AreEqual("%50\\%\\_off\\\\%", command.Parameters["@Search"]);
        Assert.AreEqual("Поддержка", command.Parameters["@w0"]);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("   ")]
    public void BuildSearch_EmptyText_NoIlike(string? text)
    {
        SqlCommandData command = SqlBuilder.BuildSearch("Cards", new[] { "Name" }, text);

        Assert.AreEqual("SELECT * FROM \"Cards\"", command.Sql);
        Assert.IsEmpty(command.Parameters);
    }

    [TestMethod]
    public void BuildSearch_InjectionStaysInParameter()
    {
        SqlCommandData command = SqlBuilder.BuildSearch("Cards", new[] { "Name" }, "' OR 1=1 --");

        Assert.DoesNotContain("1=1", command.Sql);
        Assert.AreEqual("%' OR 1=1 --%", command.Parameters["@Search"]);
    }

    [TestMethod]
    public void BuildSelectByIds_UsesArrayParameter()
    {
        SqlCommandData command = SqlBuilder.BuildSelectByIds("Users", new[] { 3, 1, 3 });

        Assert.AreEqual("SELECT * FROM \"Users\" WHERE \"Id\" = ANY(@Ids)", command.Sql);
        CollectionAssert.AreEqual(new[] { 3, 1 }, (int[])command.Parameters["@Ids"]);
    }

    [TestMethod]
    public void BuildInsertReturningId_AddsReturning()
    {
        SqlCommandData command = SqlBuilder.BuildInsertReturningId("Users", new TestUser { Name = "A", Email = "a@a.a", Age = 1 });

        Assert.EndsWith("RETURNING \"Id\"", command.Sql);
        Assert.HasCount(3, command.Parameters);
    }

    [TestMethod]
    public void GetColumns_SkipsNavigationAndNotMapped()
    {
        string[] columns = SqlBuilder.GetColumns(typeof(TestCard)).Select(p => p.Name).ToArray();

        CollectionAssert.AreEqual(new[] { "Name", "Rating", "ExpansionId" }, columns);
    }

    [TestMethod]
    public void Validate_ValidEntity_NoErrors()
    {
        var card = new TestCard { Name = "Эгоизм", Rating = 3, Code = "ab_1" };

        Assert.IsEmpty(EntityValidator.Validate(card));
    }

    [TestMethod]
    public void Validate_InvalidEntity_ReturnsAllErrors()
    {
        var card = new TestCard { Name = " ", Rating = 9, Code = "bad code!" };

        IReadOnlyList<ValidationError> errors = EntityValidator.Validate(card);

        CollectionAssert.AreEquivalent(new[] { "Name", "Rating", "Code" }, errors.Select(e => e.Property).ToArray());
        Assert.AreEqual("Название обязательно", errors.First(e => e.Property == "Name").Message);
    }

    [TestMethod]
    public void Validate_TooLong_ReturnsMaxLengthError()
    {
        var card = new TestCard { Name = new string('a', 11), Rating = 1 };

        IReadOnlyList<ValidationError> errors = EntityValidator.Validate(card);

        Assert.HasCount(1, errors);
        Assert.Contains("10", errors[0].Message);
    }

    [TestMethod]
    public async Task InsertAsync_InvalidEntity_ThrowsBeforeConnecting()
    {
        var orm = new OrmContext(FakeConnectionString);

        var exception = await Assert.ThrowsExactlyAsync<EntityValidationException>(() =>
            orm.InsertAsync("Cards", new TestCard { Name = "", Rating = 1 }));

        Assert.AreEqual("Name", exception.Errors[0].Property);
    }

    [TestMethod]
    public async Task UpdateAsync_InvalidEntity_ThrowsBeforeConnecting()
    {
        var orm = new OrmContext(FakeConnectionString);

        await Assert.ThrowsExactlyAsync<EntityValidationException>(() =>
            orm.UpdateAsync("Cards", 1, new TestCard { Name = "ok", Rating = 0 }));
    }

    [TestMethod]
    public async Task IncludeAsync_LoadsRelatedEntitiesWithOneQuery()
    {
        var orm = new FakeIncludeOrm();
        var cards = new List<TestCard>
        {
            new() { Id = 1, Name = "A", ExpansionId = 10 },
            new() { Id = 2, Name = "B", ExpansionId = 20 },
            new() { Id = 3, Name = "C", ExpansionId = 10 },
            new() { Id = 4, Name = "D", ExpansionId = null }
        };

        await orm.IncludeAsync<TestCard, TestExpansion>(cards, "Expansions", c => c.ExpansionId, (c, e) => c.Expansion = e);

        Assert.AreEqual(1, orm.Calls);
        CollectionAssert.AreEquivalent(new[] { 10, 20 }, orm.RequestedIds);
        Assert.AreEqual("Base", cards[0].Expansion!.Name);
        Assert.AreEqual("Treasures", cards[1].Expansion!.Name);
        Assert.AreSame(cards[0].Expansion, cards[2].Expansion);
        Assert.IsNull(cards[3].Expansion);
    }

    [TestMethod]
    public async Task IncludeOneAsync_NullItem_ReturnsNull()
    {
        var orm = new FakeIncludeOrm();

        TestCard? result = await orm.IncludeOneAsync<TestCard, TestExpansion>(null, "Expansions", c => c.ExpansionId, (c, e) => c.Expansion = e);

        Assert.IsNull(result);
        Assert.AreEqual(0, orm.Calls);
    }

    [TestMethod]
    public async Task GetByIdsAsync_EmptyIds_DoesNotConnect()
    {
        var orm = new OrmContext(FakeConnectionString);

        IReadOnlyList<TestExpansion> result = await orm.GetByIdsAsync<TestExpansion>("Expansions", Array.Empty<int>());

        Assert.IsEmpty(result);
    }

    private sealed class FakeIncludeOrm : IOrmContext
    {
        public int Calls { get; private set; }
        public int[] RequestedIds { get; private set; } = Array.Empty<int>();

        public Task<IReadOnlyList<T>> GetByIdsAsync<T>(string tableName, IEnumerable<int> ids, CancellationToken cancellationToken = default)
            where T : class, new()
        {
            Calls++;
            RequestedIds = ids.ToArray();
            var all = new List<TestExpansion> { new() { Id = 10, Name = "Base" }, new() { Id = 20, Name = "Treasures" } };
            return Task.FromResult<IReadOnlyList<T>>(all.Where(e => RequestedIds.Contains(e.Id)).Cast<T>().ToList());
        }

        public Task<IReadOnlyList<T>> GetAllAsync<T>(string tableName, CancellationToken cancellationToken = default) where T : class, new() => throw new NotSupportedException();
        public Task<T?> GetByIdAsync<T>(string tableName, int id, CancellationToken cancellationToken = default) where T : class, new() => throw new NotSupportedException();
        public Task<IReadOnlyList<T>> FindAsync<T>(string tableName, string column, object? value, CancellationToken cancellationToken = default) where T : class, new() => throw new NotSupportedException();
        public Task<IReadOnlyList<T>> WhereAsync<T>(string tableName, IReadOnlyDictionary<string, object?> conditions, string? orderBy = null, bool descending = false, CancellationToken cancellationToken = default) where T : class, new() => throw new NotSupportedException();
        public Task<IReadOnlyList<T>> SearchAsync<T>(string tableName, IReadOnlyList<string> columns, string? text, IReadOnlyDictionary<string, object?>? conditions = null, string? orderBy = null, CancellationToken cancellationToken = default) where T : class, new() => throw new NotSupportedException();
        public Task<int> InsertAsync<T>(string tableName, T entity, CancellationToken cancellationToken = default) where T : class => throw new NotSupportedException();
        public Task<int> InsertAndGetIdAsync<T>(string tableName, T entity, CancellationToken cancellationToken = default) where T : class => throw new NotSupportedException();
        public Task<int> UpdateAsync<T>(string tableName, int id, T entity, CancellationToken cancellationToken = default) where T : class => throw new NotSupportedException();
        public Task<int> DeleteAsync(string tableName, int id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
