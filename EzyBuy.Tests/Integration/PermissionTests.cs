using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ezybuy.Auth;

namespace EzyBuy.Tests.Integration;

// Customer c1 has one order (o1). Customer c2 should not be able to touch any of it.
public class PermissionTests : IAsyncLifetime
{
    private readonly ApiFactory _factory = new();
    private readonly HttpClient _anonymous, _admin, _c1, _c2;
    private string _order = "";

    public PermissionTests()
    {
        _anonymous = _factory.CreateClient();
        _admin = _factory.ClientFor(Roles.Admin, "admin");
        _c1 = _factory.ClientFor(Roles.Customer, "c1");
        _c2 = _factory.ClientFor(Roles.Customer, "c2");
    }

    public async Task InitializeAsync()
    {
        await _admin.PostAsJsonAsync("/customer", TestData.Customer("c1"));
        await _admin.PostAsJsonAsync("/customer", TestData.Customer("c2"));
        await _admin.PostAsJsonAsync("/product", TestData.Product());
        var response = await PlaceOrder(_c1, "c1");
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        _order = $"/order/{(await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetString()}";
    }

    public Task DisposeAsync()
    {
        _factory.Dispose();
        return Task.CompletedTask;
    }

    private static Task<HttpResponseMessage> PlaceOrder(HttpClient client, string customerId) =>
        client.PostAsJsonAsync("/order", new { customerId, items = new[] { new { productId = "p1", quantity = 1 } } });

    private Task<HttpResponseMessage> SetStatus(HttpClient client, string status) =>
        client.PutAsJsonAsync($"{_order}/status", new { status });

    private async Task AssertOrderIsPending() => Assert.Equal("Pending",
        (await _admin.GetFromJsonAsync<JsonElement>(_order)).GetProperty("status").GetString());

    [Theory]
    [InlineData("/product")]
    [InlineData("/product/p1")]
    public async Task Products_CanBeViewedByAnyone(string url)
    {
        Assert.Equal(HttpStatusCode.OK, (await _anonymous.GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task EverythingElse_NeedsALogin()
    {
        HttpResponseMessage[] responses =
        [
            await _anonymous.GetAsync("/customer"),
            await _anonymous.GetAsync("/customer/c1"),
            await _anonymous.PostAsJsonAsync("/customer", TestData.Customer("c3")),
            await _anonymous.PutAsJsonAsync("/customer/c1", TestData.Customer("c1")),
            await _anonymous.PostAsJsonAsync("/product", TestData.Product("p2")),
            await _anonymous.PutAsJsonAsync("/product/p1", TestData.Product()),
            await PlaceOrder(_anonymous, "c1"),
            await _anonymous.GetAsync("/order?customerId=c1"),
            await _anonymous.GetAsync(_order),
            await SetStatus(_anonymous, "Cancelled")
        ];
        Assert.All(responses, r => Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode));
    }

    [Fact]
    public async Task AdminEndpoints_AreForbiddenToCustomers()
    {
        HttpResponseMessage[] responses =
        [
            await _c1.GetAsync("/customer"),
            await _c1.PostAsJsonAsync("/customer", TestData.Customer("c3")),
            await _c1.PostAsJsonAsync("/product", TestData.Product("p2")),
            await _c1.PutAsJsonAsync("/product/p1", TestData.Product(price: 0.01m)),
            await SetStatus(_c1, "Shipped")
        ];
        Assert.All(responses, r => Assert.Equal(HttpStatusCode.Forbidden, r.StatusCode));
        await AssertOrderIsPending();
    }

    [Fact]
    public async Task Customers_CanUseTheirOwnData()
    {
        Assert.Equal(HttpStatusCode.OK, (await _c1.GetAsync("/customer/c1")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await _c1.PutAsJsonAsync("/customer/c1", TestData.Customer("c1", "Bea"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _c1.GetAsync(_order)).StatusCode);
        Assert.Equal(1, (await _c1.GetFromJsonAsync<JsonElement>("/order?customerId=c1")).GetArrayLength());
        Assert.Equal(HttpStatusCode.NoContent, (await SetStatus(_c1, "cancelled")).StatusCode);
    }

    [Fact]
    public async Task OtherCustomersData_LooksLikeItDoesNotExist()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await _c2.GetAsync("/customer/c1")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _c2.PutAsJsonAsync("/customer/c1", TestData.Customer("c1", "Eve"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _c2.GetAsync(_order)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SetStatus(_c2, "Cancelled")).StatusCode);

        await AssertOrderIsPending();
        var profile = await _admin.GetFromJsonAsync<JsonElement>("/customer/c1");
        Assert.Equal("Ada", profile.GetProperty("name").GetString());
    }

    [Theory]
    [InlineData("c1")]
    [InlineData("nobody")] // Same answer whether or not the customer exists.
    public async Task OrdersForAnotherCustomer_AreForbidden(string customerId)
    {
        Assert.Equal(HttpStatusCode.Forbidden, (await PlaceOrder(_c2, customerId)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await _c2.GetAsync($"/order?customerId={customerId}")).StatusCode);
    }
}
