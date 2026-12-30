using ezybuy.Interfaces;
using ezybuy.models;
using ezybuy.services;

namespace EzyBuy.Tests.Services;

public class OrderServiceTests : IDisposable
{
    private readonly TestDatabase _db = new();

    public OrderServiceTests()
    {
        using var context = _db.NewContext();
        context.Products.AddRange(TestData.Product("p1"), TestData.Product("p2"));
        context.SaveChanges();
    }

    public void Dispose() => _db.Dispose();

    private async Task<OrderModel> CreateOrder(string customerId = "c1", params OrderItemModel[] items)
    {
        using var context = _db.NewContext();
        return await new OrderService(context)
            .CreateOrder(customerId, items.Length > 0 ? items.ToList() : [TestData.Item()]);
    }

    private async Task<OrderModel?> Load(string orderId)
    {
        using var context = _db.NewContext();
        return await new OrderService(context).GetOrderById(orderId);
    }

    [Fact]
    public async Task CreateOrder_CalculatesTotal_AndStartsPending()
    {
        var order = await CreateOrder("c1",
            TestData.Item("p1", quantity: 2, unitPrice: 2.5m),
            TestData.Item("p2", quantity: 3, unitPrice: 10m));

        Assert.Equal(35m, order.TotalAmount);
        Assert.Equal(OrderStatus.Pending, order.Status);
    }

    [Fact]
    public async Task CreateOrder_KeepsMoneyExact()
    {
        var order = await CreateOrder("c1",
            TestData.Item("p1", quantity: 3, unitPrice: 0.10m),
            TestData.Item("p2", quantity: 1, unitPrice: 1234567.89m));

        Assert.Equal(1234568.19m, (await Load(order.Id))!.TotalAmount);
    }

    [Fact]
    public async Task CreateOrder_SavesItsItems()
    {
        var order = await CreateOrder("c1", TestData.Item("p1", 2), TestData.Item("p2", 1));

        var saved = await Load(order.Id);
        Assert.NotNull(saved);
        Assert.Equal(["p1", "p2"], saved.items.Select(i => i.ProductId).Order());
        Assert.All(saved.items, i => Assert.Equal(order.Id, i.OrderId));
    }

    [Fact]
    public async Task GetOrderById_ReturnsNull_WhenMissing()
    {
        Assert.Null(await Load("nope"));
    }

    [Fact]
    public async Task GetOrdersByCustomerId_ReturnsOnlyThatCustomersOrders()
    {
        var mine = await CreateOrder("c1");
        await CreateOrder("c2");

        using var context = _db.NewContext();
        var orders = await new OrderService(context).GetOrdersByCustomerId("c1");
        Assert.Equal(mine.Id, Assert.Single(orders).Id);
    }

    [Theory]
    [InlineData("Shipped")]
    [InlineData("shipped")]
    public async Task UpdateOrderStatus_SavesAValidStatus(string status)
    {
        var order = await CreateOrder();

        using (var context = _db.NewContext())
            Assert.Equal(UpdateStatusResult.Updated, await new OrderService(context).UpdateOrderStatus(order.Id, status));

        Assert.Equal(OrderStatus.Shipped, (await Load(order.Id))!.Status);
    }

    [Theory]
    [InlineData("Lost")]
    [InlineData("99")]
    [InlineData("")]
    public async Task UpdateOrderStatus_RejectsAnInvalidStatus(string status)
    {
        var order = await CreateOrder();

        using (var context = _db.NewContext())
            Assert.Equal(UpdateStatusResult.InvalidStatus, await new OrderService(context).UpdateOrderStatus(order.Id, status));

        Assert.Equal(OrderStatus.Pending, (await Load(order.Id))!.Status);
    }

    [Fact]
    public async Task UpdateOrderStatus_ReportsNotFound_WhenMissing()
    {
        using var context = _db.NewContext();
        Assert.Equal(UpdateStatusResult.OrderNotFound, await new OrderService(context).UpdateOrderStatus("nope", "Shipped"));
    }
}
