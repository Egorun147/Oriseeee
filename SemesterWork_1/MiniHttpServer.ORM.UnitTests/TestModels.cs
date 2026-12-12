namespace MiniHttpServer.ORM.UnitTests;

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

public class TestExpansion
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Year { get; set; }
    public string Description { get; set; } = string.Empty;
}

public class TestCard
{
    public int Id { get; set; }

    [MiniHttpServer.ORM.Validation.Required(ErrorMessage = "Название обязательно")]
    [MiniHttpServer.ORM.Validation.MaxLength(10)]
    public string Name { get; set; } = string.Empty;

    [MiniHttpServer.ORM.Validation.Range(1, 5)]
    public int Rating { get; set; } = 1;

    public int? ExpansionId { get; set; }

    [MiniHttpServer.ORM.Validation.NotMapped]
    [MiniHttpServer.ORM.Validation.Regex("^[a-z0-9_]+$")]
    public string? Code { get; set; }

    public TestExpansion? Expansion { get; set; }
}
