using System.Security.Claims;
using System.Text;
using ezybuy.models;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace ezybuy.Auth;

// Creates the signed token a client gets at login, and says how to check one.
public class TokenService(IConfiguration configuration)
{
    public const string CustomerIdClaim = "customer_id";
    public const string RoleClaim = "role";
    public const string Issuer = "ezybuy";
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(1);

    public (string Token, DateTime ExpiresAt) CreateToken(UserModel user)
    {
        var expiresAt = DateTime.UtcNow.Add(Lifetime);
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = Issuer,
            Expires = expiresAt,
            Subject = new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, user.Id),
                new Claim(RoleClaim, user.Role),
                new Claim(CustomerIdClaim, user.CustomerId)
            ]),
            SigningCredentials = new SigningCredentials(SigningKey(configuration), SecurityAlgorithms.HmacSha256)
        });
        return (token, expiresAt);
    }

    public static TokenValidationParameters ValidationParameters(IConfiguration configuration) => new()
    {
        ValidIssuer = Issuer,
        ValidAudience = Issuer,
        IssuerSigningKey = SigningKey(configuration),
        ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
        RoleClaimType = RoleClaim,
        ClockSkew = TimeSpan.FromSeconds(30)
    };

    // Anyone who knows this key can log in as anyone, so it must never be in git.
    public static SymmetricSecurityKey SigningKey(IConfiguration configuration)
    {
        var key = configuration["Jwt:Key"];
        if (key == null || key.Length < 32)
        {
            throw new InvalidOperationException(
                "Jwt:Key must be set to at least 32 random characters. " +
                "For development: dotnet user-secrets set Jwt:Key \"$(openssl rand -base64 48)\"");
        }
        return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
    }
}
