namespace ezybuy.Interfaces;


interface IPayment
{
    string Id { get; set; }
    string OrderId { get; set; }
    float Amount { get; set; }
    string PaymentMethod { get; set; }
    string Status { get; set; }
    string CreatedAt { get; set; }
}