namespace ezybuy.models;

// A login. Kept apart from CustomerModel so the password hash is never sent to clients.
public class UserModel
{
    public required string Id { get; set; }
    public required string Email { get; set; }
    public required string PasswordHash { get; set; }
    public required string Role { get; set; }
    public required string CustomerId { get; set; }
}
