namespace ServerOris.Models;

public sealed class InventoryItem
{
    public int Id { get; set; }
    public string Product { get; set; } = "";
    public int Quantity { get; set; }
    public string Status { get; set; } = "active";
}
