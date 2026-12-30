using System.Net;
using System.Net.Http.Headers;
using ezybuy.Auth;
using ezybuy.Data;
using Microsoft.AspNetCore.Builder;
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

    // The in-memory server has no real connections, so tests say which IP they come from.
    public HttpClient ClientFrom(string ip)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Add(TestIpHeader, ip);
        return client;
    }

    private const string TestIpHeader = "X-Test-Ip";

    private class TestIpFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, nextStep) =>
            {
                if (IPAddress.TryParse(context.Request.Headers[TestIpHeader], out var ip))
                {
                    context.Connection.RemoteIpAddress = ip;
                }
                return nextStep(context);
            });
            next(app);
        };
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
            services.AddSingleton<IStartupFilter, TestIpFilter>();
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) _db.Dispose();
    }
}
