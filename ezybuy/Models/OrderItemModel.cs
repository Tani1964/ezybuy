using ezybuy.Interfaces;

namespace ezybuy.models;

public class OrderItemModel : IOrderItem
{
    public required string OrderId { get; set; }
    public required string ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}
