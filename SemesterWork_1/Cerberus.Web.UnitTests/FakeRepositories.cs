using Cerberus.Web.Models;
using Cerberus.Web.Repositories;
using Cerberus.Web.Services;

namespace Cerberus.Web.UnitTests;

public class FakeRepository<T> where T : class, new()
{
    protected readonly Dictionary<int, T> Items = new();
    private int nextId = 1;

    public int Count => Items.Count;

    public IEnumerable<T> All => Items.Values;

    public Task<IReadOnlyList<T>> GetAllAsync() => Task.FromResult<IReadOnlyList<T>>(Items.Values.ToList());

    public Task<T?> GetByIdAsync(int id) => Task.FromResult(Items.GetValueOrDefault(id));

    public Task<int> AddAsync(T entity)
    {
        MiniHttpServer.ORM.Validation.EntityValidator.EnsureValid(entity);
        int id = nextId++;
        typeof(T).GetProperty("Id")!.SetValue(entity, id);
        Items[id] = entity;
        return Task.FromResult(id);
    }

    public Task<bool> UpdateAsync(int id, T entity)
    {
        if (!Items.ContainsKey(id)) return Task.FromResult(false);
        MiniHttpServer.ORM.Validation.EntityValidator.EnsureValid(entity);
        typeof(T).GetProperty("Id")!.SetValue(entity, id);
        Items[id] = entity;
        return Task.FromResult(true);
    }

    public Task<bool> DeleteAsync(int id) => Task.FromResult(Items.Remove(id));
}

public class FakeUserRepository : FakeRepository<User>, IUserRepository
{
    public Task<User?> FindByLoginAsync(string login) =>
        Task.FromResult(Items.Values.FirstOrDefault(u => u.Login == login));

    public Task<User?> FindByEmailAsync(string email) =>
        Task.FromResult(Items.Values.FirstOrDefault(u => u.Email == email));
}

public class FakeExpansionRepository : FakeRepository<Expansion>, IExpansionRepository
{
}

public class FakeCardRepository : FakeRepository<Card>, ICardRepository
{
    public Task<IReadOnlyList<Card>> SearchAsync(string? text, string? kind, int? expansionId = null)
    {
        IEnumerable<Card> result = Items.Values;
        if (!string.IsNullOrEmpty(text)) result = result.Where(c => c.Name.Contains(text, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrEmpty(kind)) result = result.Where(c => c.Kind == kind);
        if (expansionId.HasValue) result = result.Where(c => c.ExpansionId == expansionId);
        return Task.FromResult<IReadOnlyList<Card>>(result.ToList());
    }

    public Task<Card?> GetWithExpansionAsync(int id) => GetByIdAsync(id);
}

public class FakeRuleSectionRepository : FakeRepository<RuleSection>, IRuleSectionRepository
{
    public Task<IReadOnlyList<RuleSection>> GetOrderedAsync() =>
        Task.FromResult<IReadOnlyList<RuleSection>>(Items.Values.OrderBy(r => r.SortOrder).ToList());
}

public class FakeIconProvider : ICardIconProvider
{
    public CardIcons? Find(string cardName) => cardName == "Эгоизм"
        ? new CardIcons
        {
            Name = cardName,
            SimpleText = "Вперёд на 1",
            Simple = new() { new IconToken { Icon = "me", HasIcon = true, Value = "1" } },
            CostText = "Сброс",
            Cost = new() { new IconToken { Icon = "card", HasIcon = true, Value = "1" } }
        }
        : null;
}
