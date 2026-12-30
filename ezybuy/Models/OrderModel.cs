using ezybuy.Interfaces;

namespace ezybuy.models;

public class OrderModel : IOrder
{
    public required string Id { get; set; }
    public required string CustomerId { get; set; }
    public required List<OrderItemModel> items { get; set; }
    public decimal TotalAmount { get; set; }
    public OrderStatus Status { get; set; }
    public required string CreatedAt { get; set; }
}