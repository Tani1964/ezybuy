using System.ComponentModel.DataAnnotations;

namespace ezybuy.DTOs;

public class RegisterRequest
{
    [EmailAddress]
    public required string Email { get; set; }

    [StringLength(128, MinimumLength = 8)]
    public required string Password { get; set; }

    public required string Name { get; set; }
    public required string PhoneNumber { get; set; }
    public required string Address { get; set; }
}
