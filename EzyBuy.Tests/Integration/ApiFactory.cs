using System.Net.Http.Headers;
using ezybuy.Auth;
using ezybuy.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EzyBuy.Tests.Integration;

// Runs the real app in memory, with PostgreSQL swapped for a test database.
public class ApiFactory : WebApplicationFactory<Program>
{
    public const string SigningKey = "test-only-signing-key-that-is-long-enough";

    private readonly TestDatabase _db = new();

    // A client that is already logged in, without going through /auth/login.
    public HttpClient ClientFor(string role, string customerId)
    {
        var (token, _) = Services.GetRequiredService<TokenService>().CreateToken(new()
        {
            Id = $"user-{customerId}",
            Email = "someone@example.com",
            PasswordHash = "",
            Role = role,
            CustomerId = customerId
        });
        return ClientWithToken(token);
    }

    public HttpClient ClientWithToken(string token)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    public AppDbContext NewContext() => _db.NewContext();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("Jwt:Key", SigningKey);
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<AppDbContext>();
            services.AddScoped(_ => _db.NewContext());
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) _db.Dispose();
    }
}
