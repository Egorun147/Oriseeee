using System.Data;

namespace MiniHttpServer.ORM.UnitTests;

[TestClass]
public class OrmContextTests
{
    private const string FakeConnectionString = "Host=localhost;Port=1;Database=none;Username=none;Password=none";

    [TestMethod]
    [DataRow("Users")]
    [DataRow("products")]
    [DataRow("_table_1")]
    public void EscapeIdentifier_ValidName_ReturnsQuotedName(string name)
    {
        string result = SqlBuilder.EscapeIdentifier(name);

        Assert.AreEqual($"\"{name}\"", result);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    [DataRow("1Users")]
    [DataRow("Users; DROP TABLE Users")]
    [DataRow("Users--")]
    [DataRow("\"Users\"")]
    [DataRow("dbo.Users")]
    public void EscapeIdentifier_InvalidName_Throws(string name)
    {
        Assert.ThrowsExactly<ArgumentException>(() => SqlBuilder.EscapeIdentifier(name));
    }

    [TestMethod]
    public void BuildSelectAll_ReturnsSelectFromTable()
    {
        SqlCommandData command = SqlBuilder.BuildSelectAll("Users");

        Assert.AreEqual("SELECT * FROM \"Users\"", command.Sql);
        Assert.IsEmpty(command.Parameters);
    }

    [TestMethod]
    public void BuildInsert_User_UsesParametersWithoutId()
    {
        var user = new TestUser { Id = 99, Name = "Oleg", Email = "oleg@example.com", Age = 22 };

        SqlCommandData command = SqlBuilder.BuildInsert("Users", user);

        Assert.AreEqual(
            "INSERT INTO \"Users\" (\"Name\", \"Email\", \"Age\") VALUES (@Name, @Email, @Age)",
            command.Sql);
        Assert.HasCount(3, command.Parameters);
        Assert.AreEqual("Oleg", command.Parameters["@Name"]);
        Assert.AreEqual("oleg@example.com", command.Parameters["@Email"]);
        Assert.AreEqual(22, command.Parameters["@Age"]);
        Assert.IsFalse(command.Parameters.ContainsKey("@Id"));
    }

    [TestMethod]
    public void BuildInsert_ValueWithQuotes_StaysInParameter()
    {
        var user = new TestUser { Name = "x'); DROP TABLE \"Users\";--", Email = "a@b.c", Age = 1 };

        SqlCommandData command = SqlBuilder.BuildInsert("Users", user);

        Assert.DoesNotContain("DROP", command.Sql);
        Assert.AreEqual(user.Name, command.Parameters["@Name"]);
    }

    [TestMethod]
    public void BuildInsert_NullValue_BecomesDbNull()
    {
        var product = new TestProduct { Name = "Book", Price = 10m, CreatedAt = null };

        SqlCommandData command = SqlBuilder.BuildInsert("Products", product);

        Assert.AreEqual(DBNull.Value, command.Parameters["@CreatedAt"]);
    }

    [TestMethod]
    public void BuildUpdate_User_SetsFieldsAndFiltersById()
    {
        var user = new TestUser { Id = 5, Name = "Oleg", Email = "new@example.com", Age = 23 };

        SqlCommandData command = SqlBuilder.BuildUpdate("Users", 1, user);

        Assert.AreEqual(
            "UPDATE \"Users\" SET \"Name\" = @Name, \"Email\" = @Email, \"Age\" = @Age WHERE \"Id\" = @Id",
            command.Sql);
        Assert.AreEqual(1, command.Parameters["@Id"]);
        Assert.AreEqual(23, command.Parameters["@Age"]);
    }

    [TestMethod]
    public void BuildUpdate_DoesNotChangePrimaryKey()
    {
        var user = new TestUser { Id = 777, Name = "A", Email = "a@a.a", Age = 1 };

        SqlCommandData command = SqlBuilder.BuildUpdate("Users", 3, user);

        Assert.DoesNotContain("\"Id\" = @Id,", command.Sql);
        Assert.StartsWith("UPDATE \"Users\" SET \"Name\"", command.Sql);
        Assert.AreEqual(3, command.Parameters["@Id"]);
    }

    [TestMethod]
    public void BuildDelete_UsesIdParameter()
    {
        SqlCommandData command = SqlBuilder.BuildDelete("Users", 4);

        Assert.AreEqual("DELETE FROM \"Users\" WHERE \"Id\" = @Id", command.Sql);
        Assert.AreEqual(4, command.Parameters["@Id"]);
    }

    [TestMethod]
    public void BuildSelectById_UsesIdParameter()
    {
        SqlCommandData command = SqlBuilder.BuildSelectById("Products", 2);

        Assert.AreEqual("SELECT * FROM \"Products\" WHERE \"Id\" = @Id", command.Sql);
        Assert.AreEqual(2, command.Parameters["@Id"]);
    }

    [TestMethod]
    public void BuildInsert_Product_WorksWithAnotherModel()
    {
        var product = new TestProduct { Name = "Мышь", Price = 990.5m };

        SqlCommandData command = SqlBuilder.BuildInsert("Products", product);

        Assert.AreEqual(
            "INSERT INTO \"Products\" (\"Name\", \"Price\", \"CreatedAt\") VALUES (@Name, @Price, @CreatedAt)",
            command.Sql);
        Assert.AreEqual(990.5m, command.Parameters["@Price"]);
    }

    [TestMethod]
    public void BuildInsert_NullEntity_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => SqlBuilder.BuildInsert<TestUser>("Users", null!));
    }

    [TestMethod]
    public void BuildInsert_ModelWithoutColumns_Throws()
    {
        Assert.ThrowsExactly<ArgumentException>(() => SqlBuilder.BuildInsert("Table", new OnlyId()));
    }

    [TestMethod]
    public async Task MapAllAsync_Users_MapsColumnsToProperties()
    {
        var table = new DataTable();
        table.Columns.Add("id", typeof(int));
        table.Columns.Add("NAME", typeof(string));
        table.Columns.Add("Email", typeof(string));
        table.Columns.Add("Age", typeof(int));
        table.Columns.Add("Extra", typeof(string));
        table.Rows.Add(1, "Alex", "alex@example.com", 20, "x");
        table.Rows.Add(2, "Maria", "maria@example.com", 21, "y");

        List<TestUser> users = await EntityMapper.MapAllAsync<TestUser>(table.CreateDataReader());

        Assert.HasCount(2, users);
        Assert.AreEqual(1, users[0].Id);
        Assert.AreEqual("Alex", users[0].Name);
        Assert.AreEqual("maria@example.com", users[1].Email);
        Assert.AreEqual(21, users[1].Age);
    }

    [TestMethod]
    public async Task MapAllAsync_Products_ConvertsTypesAndNulls()
    {
        var table = new DataTable();
        table.Columns.Add("Id", typeof(long));
        table.Columns.Add("Name", typeof(string));
        table.Columns.Add("Price", typeof(double));
        table.Columns.Add("CreatedAt", typeof(DateTime));
        table.Rows.Add(5L, "Book", 10.5, DBNull.Value);

        List<TestProduct> products = await EntityMapper.MapAllAsync<TestProduct>(table.CreateDataReader());

        Assert.HasCount(1, products);
        Assert.AreEqual(5, products[0].Id);
        Assert.AreEqual(10.5m, products[0].Price);
        Assert.IsNull(products[0].CreatedAt);
    }

    [TestMethod]
    public async Task MapAllAsync_EmptyTable_ReturnsEmptyList()
    {
        var table = new DataTable();
        table.Columns.Add("Id", typeof(int));

        List<TestUser> users = await EntityMapper.MapAllAsync<TestUser>(table.CreateDataReader());

        Assert.IsEmpty(users);
    }

    [TestMethod]
    public void ConvertValue_SqlValues_ConvertsToCSharpTypes()
    {
        Assert.AreEqual(5, EntityMapper.ConvertValue(5L, typeof(int)));
        Assert.AreEqual(2.5m, EntityMapper.ConvertValue(2.5, typeof(decimal)));
        Assert.IsTrue((bool)EntityMapper.ConvertValue(1, typeof(bool))!);
        Assert.AreEqual(7, EntityMapper.ConvertValue(7, typeof(int?)));
        Assert.IsNull(EntityMapper.ConvertValue(DBNull.Value, typeof(int?)));
        Assert.AreEqual(TestStatus.Blocked, EntityMapper.ConvertValue(1, typeof(TestStatus)));
        Assert.AreEqual(TestStatus.Active, EntityMapper.ConvertValue("active", typeof(TestStatus)));
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("   ")]
    public void Constructor_EmptyConnectionString_Throws(string? connectionString)
    {
        Assert.Throws<ArgumentException>(() => new OrmContext(connectionString!));
    }

    [TestMethod]
    public async Task GetAllAsync_InvalidTableName_ThrowsBeforeConnecting()
    {
        var orm = new OrmContext(FakeConnectionString);

        await Assert.ThrowsExactlyAsync<ArgumentException>(() => orm.GetAllAsync<TestUser>("Users; DROP TABLE Users"));
    }

    [TestMethod]
    public async Task InsertAsync_NullEntity_ThrowsBeforeConnecting()
    {
        var orm = new OrmContext(FakeConnectionString);

        await Assert.ThrowsExactlyAsync<ArgumentNullException>(() => orm.InsertAsync<TestUser>("Users", null!));
    }

    [TestMethod]
    public async Task DeleteAsync_InvalidTableName_ThrowsBeforeConnecting()
    {
        var orm = new OrmContext(FakeConnectionString);

        await Assert.ThrowsExactlyAsync<ArgumentException>(() => orm.DeleteAsync("", 1));
    }
}
