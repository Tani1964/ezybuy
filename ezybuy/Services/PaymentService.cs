using ezybuy.Interfaces;

namespace ezybuy.services;

interface IPaymentService
{
    void ProcessPayment(string orderId, float amount);
    bool ValidatePayment(string paymentDetails);
}

class PaymentService : IPaymentService
{
    public void ProcessPayment(string orderId, float amount)
    {
        // Implement payment processing logic here
    }

    public bool ValidatePayment(string paymentDetails)
    {
        // Implement payment validation logic here
        return true;
    }
}