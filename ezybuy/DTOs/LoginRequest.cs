using System.ComponentModel.DataAnnotations;

namespace ezybuy.DTOs;

public class LoginRequest
{
    [StringLength(254)]
    public required string Email { get; set; }
    [StringLength(128)] // The longest password RegisterRequest allows.
    public required string Password { get; set; }
}
