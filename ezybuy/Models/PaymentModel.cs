using ezybuy.Interfaces;

namespace ezybuy.models;

public class PaymentModel : IPayment
{
    public required string Id { get; set; }
    public required string OrderId { get; set; }
    public decimal Amount { get; set; }
    public required string PaymentMethod { get; set; }
    public required string Status { get; set; }
    public required string CreatedAt { get; set; }
}