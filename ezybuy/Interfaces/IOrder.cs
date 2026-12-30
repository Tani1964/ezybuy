using ezybuy.models;

namespace ezybuy.Interfaces;

public interface IOrder
{
    string Id { get; set; }
    string CustomerId { get; set; }
    List<OrderItemModel> items { get; set; }
    decimal TotalAmount { get; set; }
    OrderStatus Status  { get; set; }
    string CreatedAt { get; set; }
}

// Keep these in order: OrderService only lets an order move forward.
public enum OrderStatus
{
    Pending,
    Processing,
    Shipped,
    Delivered,
    Cancelled
}