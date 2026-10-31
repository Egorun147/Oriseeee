using ServerOris.Models;

namespace ServerOris.Services;

public class InventoryService
{
    private readonly List<InventoryItem> items = new();
    private int nextId = 1;

    public InventoryItem Create(string? product, int quantity)
    {
        string name = Validate(product, quantity);
        var item = new InventoryItem
        {
            Id = nextId++,
            Product = name,
            Quantity = quantity,
            Status = "active"
        };
        items.Add(item);
        return item;
    }

    public IReadOnlyList<InventoryItem> GetAll(int? minQuantity = null)
    {
        if (minQuantity < 0)
            throw new ArgumentException("Минимальное количество не может быть отрицательным.");

        return items.Where(item => !minQuantity.HasValue || item.Quantity >= minQuantity.Value).ToList();
    }

    public InventoryItem GetById(int id)
    {
        if (id <= 0)
            throw new ArgumentException("Id должен быть положительным целым числом.");

        return items.FirstOrDefault(item => item.Id == id)
            ?? throw new KeyNotFoundException("Товар не найден.");
    }

    public InventoryItem Update(int id, string? product, int quantity, string? status)
    {
        string name = Validate(product, quantity);
        if (status != "active" && status != "written_off")
            throw new ArgumentException("Статус должен быть active или written_off.");

        InventoryItem item = GetById(id);
        item.Product = name;
        item.Quantity = quantity;
        item.Status = status;
        return item;
    }

    public int GetTotalActiveQuantity(int? minQuantity = null)
    {
        return GetAll(minQuantity).Where(item => item.Status == "active").Sum(item => item.Quantity);
    }

    private static string Validate(string? product, int quantity)
    {
        string name = product?.Trim() ?? "";
        if (name.Length < 2 || name.Length > 80)
            throw new ArgumentException("Название должно содержать от 2 до 80 символов.");
        if (quantity < 1 || quantity > 100)
            throw new ArgumentException("Количество должно быть от 1 до 100.");

        return name;
    }
}
