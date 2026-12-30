using ezybuy.Interfaces;

namespace ezybuy.models;

public class CustomerModel : ICustomer
{
    public required string Id { get; set; }
    public required string Name { get; set; }
    public required string Email { get; set; }
    public required string PhoneNumber { get; set; }
    public required string Address { get; set; }
}