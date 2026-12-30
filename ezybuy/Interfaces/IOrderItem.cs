namespace ezybuy.Interfaces;

public interface IOrderItem
{
    string OrderId { get; set; } 
    string ProductId { get; set; }
    int Quantity { get; set; }
    decimal UnitPrice { get; set; }
}