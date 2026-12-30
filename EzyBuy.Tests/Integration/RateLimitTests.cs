using System.Net;
using System.Net.Http.Json;

namespace EzyBuy.Tests.Integration;

public class RateLimitTests : IAsyncLifetime
{
    private const string Email = "ada@example.com";
    private const string Password = "correct horse";

    private readonly ApiFactory _factory = new();
    private readonly HttpClient _attacker;
    private readonly HttpClient _customer;

    public RateLimitTests()
    {
        _attacker = _factory.ClientFrom("203.0.113.1");
        _customer = _factory.ClientFrom("198.51.100.1");
    }

    public async Task InitializeAsync()
    {
        var response = await _customer.PostAsJsonAsync("/auth/register",
            new { email = Email, password = Password, name = "Ada", phoneNumber = "123", address = "1 Main St" });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    public Task DisposeAsync()
    {
        _factory.Dispose();
        return Task.CompletedTask;
    }

    private static Task<HttpResponseMessage> Login(HttpClient client, string email, string password) =>
        client.PostAsJsonAsync("/auth/login", new { email, password });

    private async Task GuessTenTimes(string email = Email)
    {
        for (var i = 0; i < 10; i++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await Login(_attacker, email, $"wrong guess {i}")).StatusCode);
        }
    }

    private static void AssertLimited(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.True(response.Headers.RetryAfter?.Delta > TimeSpan.Zero);
    }

    [Fact]
    public async Task Guessing_IsStopped_EvenIfTheNextPasswordIsRight()
    {
        await GuessTenTimes();
        AssertLimited(await Login(_attacker, Email, Password));
    }

    [Fact]
    public async Task Guessing_CannotContinueByChangingHowTheEmailIsWritten()
    {
        await GuessTenTimes();
        AssertLimited(await Login(_attacker, " ADA@Example.com ", Password));
    }

    [Fact]
    public async Task Guessing_IsLimitedTheSameWay_ForUnknownEmails()
    {
        // Otherwise the limit itself would reveal which accounts exist.
        await GuessTenTimes("nobody@example.com");
        AssertLimited(await Login(_attacker, "nobody@example.com", Password));
    }

    [Fact]
    public async Task AnAttacker_CannotLockTheRealCustomerOut()
    {
        await GuessTenTimes();
        AssertLimited(await Login(_attacker, Email, Password));

        Assert.Equal(HttpStatusCode.OK, (await Login(_customer, Email, Password)).StatusCode);
    }

    // Requests with an empty body still count, and avoid the slow password hashing.
    private static async Task SendThirtyRequests(Func<int, HttpClient> client)
    {
        for (var i = 0; i < 30; i++)
        {
            Assert.Equal(HttpStatusCode.BadRequest,
                (await client(i).PostAsJsonAsync("/auth/register", new { })).StatusCode);
        }
    }

    [Fact]
    public async Task OneAddress_IsLimitedAcrossAllAccounts_ButCanStillBrowse()
    {
        await SendThirtyRequests(_ => _attacker);

        AssertLimited(await Login(_attacker, "someone-new@example.com", Password));
        AssertLimited(await _attacker.PostAsJsonAsync("/auth/register", new { }));
        Assert.Equal(HttpStatusCode.OK, (await _attacker.GetAsync("/product")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Login(_customer, Email, Password)).StatusCode);
    }

    [Fact]
    public async Task OneIPv6Network_CountsAsOneAddress()
    {
        // A home connection gets a whole /64: billions of addresses to rotate through.
        await SendThirtyRequests(i => _factory.ClientFrom($"2001:db8:0:1::{i + 1:x}"));

        AssertLimited(await Login(_factory.ClientFrom("2001:db8:0:1::ffff"), Email, Password));
        Assert.Equal(HttpStatusCode.OK, (await Login(_factory.ClientFrom("2001:db8:0:2::1"), Email, Password)).StatusCode);
    }
}
