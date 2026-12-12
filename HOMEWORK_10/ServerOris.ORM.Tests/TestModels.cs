namespace ServerOris.ORM.Tests;

public class TestUser
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int Age { get; set; }
}

public class TestProduct
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public DateTime? CreatedAt { get; set; }
}

public enum TestStatus
{
    Active,
    Blocked
}

public class TestAccount
{
    public int Id { get; set; }
    public TestStatus Status { get; set; }
    public bool IsAdmin { get; set; }
}

public class OnlyId
{
    public int Id { get; set; }
}
