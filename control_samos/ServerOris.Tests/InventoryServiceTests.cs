using ServerOris.Services;

namespace ServerOris.Tests;

[TestClass]
public class InventoryServiceTests
{
    [TestMethod]
    public void Create_ValidProduct_ReturnsActiveItem()
    {
        var service = new InventoryService();

        var result = service.Create("Мышь", 20);

        Assert.AreEqual(1, result.Id);
        Assert.AreEqual("Мышь", result.Product);
        Assert.AreEqual(20, result.Quantity);
        Assert.AreEqual("active", result.Status);
    }

    [TestMethod]
    public void GetTotalActiveQuantity_CountsOnlyActiveItemsMatchingFilter()
    {
        var service = new InventoryService();
        service.Create("Мышь", 20);
        service.Create("Клавиатура", 5);
        var monitor = service.Create("Монитор", 12);
        service.Update(monitor.Id, "Монитор", 12, "written_off");

        var result = service.GetAll(10);
        int total = service.GetTotalActiveQuantity(10);

        Assert.HasCount(2, result);
        Assert.AreEqual(20, total);
    }
}
