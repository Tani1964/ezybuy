namespace ezybuy.Interfaces;

public interface ICustomer
{
    string Id { get; set; }
    string Name { get; set; }
    string Email { get; set; }
    string PhoneNumber { get; set; }
    string Address { get; set; }
}