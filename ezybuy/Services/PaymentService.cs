using ezybuy.Interfaces;

namespace ezybuy.services;

interface IPaymentService
{
    void ProcessPayment(string orderId, decimal amount);
    bool ValidatePayment(string paymentDetails);
}

class PaymentService : IPaymentService
{
    public void ProcessPayment(string orderId, decimal amount)
    {
        // Implement payment processing logic here
    }

    public bool ValidatePayment(string paymentDetails)
    {
        // Implement payment validation logic here
        return true;
    }
}