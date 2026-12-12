using Cerberus.Web.Models;
using MiniHttpServer.ORM;
using Npgsql;

namespace Cerberus.Web.Repositories;

public interface IUserRepository
{
    Task<IReadOnlyList<User>> GetAllAsync();
    Task<User?> FindByLoginAsync(string login);
    Task<User?> FindByEmailAsync(string email);
    Task<int> AddAsync(User user);
}

internal sealed class DuplicateUserException : Exception
{
    public DuplicateUserException(string field, Exception innerException)
        : base("Пользователь с таким логином или email уже есть", innerException)
    {
        Field = field;
    }

    public string Field { get; }
}

public class UserRepository : IUserRepository
{
    private const string Table = "Users";
    private readonly IOrmContext orm;

    public UserRepository(IOrmContext orm)
    {
        this.orm = orm;
    }

    public Task<IReadOnlyList<User>> GetAllAsync()
    {
        return orm.WhereAsync<User>(Table, new Dictionary<string, object?>(), "Id");
    }

    public async Task<User?> FindByLoginAsync(string login)
    {
        IReadOnlyList<User> users = await orm.FindAsync<User>(Table, "Login", login);
        if (users.Count == 0)
        {
            return null;
        }

        return users[0];
    }

    public async Task<User?> FindByEmailAsync(string email)
    {
        IReadOnlyList<User> users = await orm.FindAsync<User>(Table, "Email", email);
        if (users.Count == 0)
        {
            return null;
        }

        return users[0];
    }

    public async Task<int> AddAsync(User user)
    {
        try
        {
            return await orm.InsertAndGetIdAsync(Table, user);
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            if (exception.ConstraintName == "Users_Login_key")
            {
                throw new DuplicateUserException(nameof(User.Login), exception);
            }

            if (exception.ConstraintName == "Users_Email_key")
            {
                throw new DuplicateUserException(nameof(User.Email), exception);
            }

            throw;
        }
    }
}

public interface IExpansionRepository
{
    Task<IReadOnlyList<Expansion>> GetAllAsync();
    Task<Expansion?> GetByIdAsync(int id);
}

public class ExpansionRepository : IExpansionRepository
{
    private const string Table = "Expansions";
    private readonly IOrmContext orm;

    public ExpansionRepository(IOrmContext orm)
    {
        this.orm = orm;
    }

    public Task<IReadOnlyList<Expansion>> GetAllAsync()
    {
        return orm.WhereAsync<Expansion>(Table, new Dictionary<string, object?>(), "Year");
    }

    public Task<Expansion?> GetByIdAsync(int id)
    {
        return orm.GetByIdAsync<Expansion>(Table, id);
    }
}

public interface ICardRepository
{
    Task<IReadOnlyList<Card>> SearchAsync(string? text, string? kind, int? expansionId = null);
    Task<Card?> GetWithExpansionAsync(int id);
    Task<int> AddAsync(Card card);
    Task<bool> UpdateAsync(int id, Card card);
    Task<bool> DeleteAsync(int id);
}

public class CardRepository : ICardRepository
{
    private const string Table = "Cards";
    private static readonly string[] SearchColumns = { "Name", "SimpleEffect", "Cost", "AdvancedEffect" };
    private readonly IOrmContext orm;

    public CardRepository(IOrmContext orm)
    {
        this.orm = orm;
    }

    public async Task<IReadOnlyList<Card>> SearchAsync(string? text, string? kind, int? expansionId = null)
    {
        var conditions = new Dictionary<string, object?>();
        if (!string.IsNullOrWhiteSpace(kind))
        {
            conditions["Kind"] = kind;
        }

        if (expansionId.HasValue)
        {
            conditions["ExpansionId"] = expansionId.Value;
        }

        IReadOnlyList<Card> cards = await orm.SearchAsync<Card>(Table, SearchColumns, text, conditions, "Id");
        await LoadExpansionsAsync(cards);
        return cards;
    }

    public async Task<Card?> GetWithExpansionAsync(int id)
    {
        Card? card = await orm.GetByIdAsync<Card>(Table, id);
        if (card == null)
        {
            return null;
        }

        await LoadExpansionsAsync(new[] { card });
        return card;
    }

    public Task<int> AddAsync(Card card)
    {
        return orm.InsertAndGetIdAsync(Table, card);
    }

    public async Task<bool> UpdateAsync(int id, Card card)
    {
        int updatedRows = await orm.UpdateAsync(Table, id, card);
        return updatedRows > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        int deletedRows = await orm.DeleteAsync(Table, id);
        return deletedRows > 0;
    }

    private async Task LoadExpansionsAsync(IReadOnlyList<Card> cards)
    {
        // Несколько карт могут ссылаться на одно дополнение. Запрашиваем его только один раз.
        var expansionIds = new HashSet<int>();
        foreach (Card card in cards)
        {
            expansionIds.Add(card.ExpansionId);
        }

        IReadOnlyDictionary<int, Expansion> expansions =
            await orm.LoadRelatedByIdsAsync<Expansion>("Expansions", expansionIds);

        foreach (Card card in cards)
        {
            expansions.TryGetValue(card.ExpansionId, out Expansion? expansion);
            card.Expansion = expansion;
        }
    }
}

public interface IRuleSectionRepository
{
    Task<IReadOnlyList<RuleSection>> GetOrderedAsync();
    Task<RuleSection?> GetByIdAsync(int id);
    Task<int> AddAsync(RuleSection section);
    Task<bool> UpdateAsync(int id, RuleSection section);
    Task<bool> DeleteAsync(int id);
}

public class RuleSectionRepository : IRuleSectionRepository
{
    private const string Table = "RuleSections";
    private readonly IOrmContext orm;

    public RuleSectionRepository(IOrmContext orm)
    {
        this.orm = orm;
    }

    public Task<IReadOnlyList<RuleSection>> GetOrderedAsync()
    {
        return orm.WhereAsync<RuleSection>(Table, new Dictionary<string, object?>(), "SortOrder");
    }

    public Task<RuleSection?> GetByIdAsync(int id)
    {
        return orm.GetByIdAsync<RuleSection>(Table, id);
    }

    public Task<int> AddAsync(RuleSection section)
    {
        return orm.InsertAndGetIdAsync(Table, section);
    }

    public async Task<bool> UpdateAsync(int id, RuleSection section)
    {
        int updatedRows = await orm.UpdateAsync(Table, id, section);
        return updatedRows > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        int deletedRows = await orm.DeleteAsync(Table, id);
        return deletedRows > 0;
    }
}
