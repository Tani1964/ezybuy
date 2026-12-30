using ezybuy.models;

namespace EzyBuy.Tests;

internal static class TestData
{
    public static CustomerModel Customer(string id = "c1", string name = "Ada") => new()
    {
        Id = id,
        Name = name,
        Email = "ada@example.com",
        PhoneNumber = "123",
        Address = "1 Main St"
    };

    public static ProductModel Product(string id = "p1", decimal price = 2.5m, int stock = 10) => new()
    {
        Id = id,
        Name = "Mug",
        Description = "A mug",
        Price = price,
        StockQuantity = stock,
        CreatedAt = "2026-01-01T00:00:00Z"
    };

    public static OrderItemModel Item(string productId = "p1", int quantity = 1, decimal unitPrice = 2.5m) => new()
    {
        OrderId = string.Empty,
        ProductId = productId,
        Quantity = quantity,
        UnitPrice = unitPrice
    };
}
