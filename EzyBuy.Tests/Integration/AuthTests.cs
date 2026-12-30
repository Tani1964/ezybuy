using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ezybuy.Auth;
using ezybuy.services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace EzyBuy.Tests.Integration;

public class AuthTests : IDisposable
{
    private const string Password = "correct horse";

    private readonly ApiFactory _factory = new();
    private readonly HttpClient _anonymous;

    public AuthTests() => _anonymous = _factory.CreateClient();

    public void Dispose() => _factory.Dispose();

    private Task<HttpResponseMessage> Register(string email = "ada@example.com", string password = Password) =>
        _anonymous.PostAsJsonAsync("/auth/register",
            new { email, password, name = "Ada", phoneNumber = "123", address = "1 Main St", role = "Admin" });

    private Task<HttpResponseMessage> Login(string email, string password) =>
        _anonymous.PostAsJsonAsync("/auth/login", new { email, password });

    private async Task<(HttpClient Client, string CustomerId)> LoggedIn(string email = "ada@example.com")
    {
        var json = await (await Login(email, Password)).Content.ReadFromJsonAsync<JsonElement>();
        return (_factory.ClientWithToken(json.GetProperty("token").GetString()!),
            json.GetProperty("customerId").GetString()!);
    }

    [Fact]
    public async Task Register_ThenLogin_GivesAccessToYourOwnProfile()
    {
        var registered = await Register();
        Assert.Equal(HttpStatusCode.Created, registered.StatusCode);
        Assert.DoesNotContain("password", await registered.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);

        var (client, customerId) = await LoggedIn();
        var profile = await client.GetFromJsonAsync<JsonElement>($"/customer/{customerId}");
        Assert.Equal("Ada", profile.GetProperty("name").GetString());
    }

    [Fact]
    public async Task Register_StoresAHash_AndIgnoresARequestedRole()
    {
        await Register(); // Asks for role = "Admin".

        using var context = _factory.NewContext();
        var user = Assert.Single(context.Users);
        Assert.Equal(Roles.Customer, user.Role);
        Assert.DoesNotContain(Password, user.PasswordHash);
    }

    [Fact]
    public async Task Register_Returns409_WhenTheEmailIsTaken_WhateverTheCase()
    {
        await Register("ada@example.com");
        Assert.Equal(HttpStatusCode.Conflict, (await Register("ADA@example.com")).StatusCode);
    }

    [Theory]
    [InlineData("not-an-email", Password)]
    [InlineData("ada@example.com", "short")]
    public async Task Register_Returns400_ForABadEmailOrPassword(string email, string password)
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await Register(email, password)).StatusCode);
    }

    [Fact]
    public async Task Login_GivesTheSameAnswer_ForAWrongPasswordAndAnUnknownEmail()
    {
        await Register();

        var wrongPassword = await Login("ada@example.com", "wrong password");
        var unknownEmail = await Login("nobody@example.com", Password);

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownEmail.StatusCode);
        Assert.Equal(await wrongPassword.Content.ReadAsStringAsync(), await unknownEmail.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task MakeAdmin_GivesAdminAccess_AtTheNextLogin()
    {
        await Register();
        using (var scope = _factory.Services.CreateScope())
        {
            var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();
            Assert.True(await auth.MakeAdmin("Ada@example.com"));
            Assert.False(await auth.MakeAdmin("nobody@example.com"));
        }

        var (client, _) = await LoggedIn();
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/customer")).StatusCode);
    }

    private static string Token(string key, DateTime expires) =>
        new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = TokenService.Issuer,
            Audience = TokenService.Issuer,
            NotBefore = expires.AddHours(-1),
            IssuedAt = expires.AddHours(-1),
            Expires = expires,
            Claims = new Dictionary<string, object> { [TokenService.RoleClaim] = Roles.Admin },
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256)
        });

    [Fact]
    public async Task ForgedAndExpiredTokens_AreRejected()
    {
        async Task<HttpStatusCode> Try(string token) =>
            (await _factory.ClientWithToken(token).GetAsync("/customer")).StatusCode;
        var soon = DateTime.UtcNow.AddMinutes(30);

        // The valid one shows the others fail for the reason they should.
        Assert.Equal(HttpStatusCode.OK, await Try(Token(ApiFactory.SigningKey, soon)));
        Assert.Equal(HttpStatusCode.Unauthorized, await Try(Token("some-other-key-that-is-also-long-enough", soon)));
        Assert.Equal(HttpStatusCode.Unauthorized, await Try(Token(ApiFactory.SigningKey, DateTime.UtcNow.AddMinutes(-5))));
    }
}
