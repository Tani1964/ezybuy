using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ezybuy.Auth;

namespace EzyBuy.Tests.Integration;

// xUnit creates this class once per test, so every test gets an empty database.
public class ApiTests : IDisposable
{
    private readonly ApiFactory _factory = new();
    private readonly HttpClient _client;

    public ApiTests() => _client = _factory.ClientFor(Roles.Admin, "admin");

    public void Dispose() => _factory.Dispose();

    private static object Body(string path, string id) =>
        path == "/customer" ? TestData.Customer(id) : TestData.Product(id);

    private async Task<JsonElement> CreateOrder()
    {
        await _client.PostAsJsonAsync("/customer", TestData.Customer());
        await _client.PostAsJsonAsync("/product", TestData.Product());
        var response = await _client.PostAsJsonAsync("/order",
            new { customerId = "c1", items = new[] { new { productId = "p1", quantity = 2 } } });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    [Theory]
    [InlineData("/customer")]
    [InlineData("/product")]
    public async Task Create_Returns201_AndTheNewItemCanBeFetched(string path)
    {
        var response = await _client.PostAsJsonAsync(path, Body(path, "x1"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var fetched = await _client.GetFromJsonAsync<JsonElement>(response.Headers.Location);
        Assert.Equal("x1", fetched.GetProperty("id").GetString());
        Assert.Equal(1, (await _client.GetFromJsonAsync<JsonElement>(path)).GetArrayLength());
    }

    [Theory]
    [InlineData("/customer")]
    [InlineData("/product")]
    public async Task Create_Returns409_ForADuplicateId(string path)
    {
        await _client.PostAsJsonAsync(path, Body(path, "x1"));
        var response = await _client.PostAsJsonAsync(path, Body(path, "x1"));
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Theory]
    [InlineData("/customer")]
    [InlineData("/product")]
    public async Task Create_Returns400_WhenFieldsAreMissing(string path)
    {
        var response = await _client.PostAsJsonAsync(path, new { id = "x1" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("/customer")]
    [InlineData("/product")]
    public async Task Update_ReturnsTheRightStatus(string path)
    {
        await _client.PostAsJsonAsync(path, Body(path, "x1"));

        Assert.Equal(HttpStatusCode.NoContent, (await _client.PutAsJsonAsync($"{path}/x1", Body(path, "x1"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PutAsJsonAsync($"{path}/x1", Body(path, "x2"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.PutAsJsonAsync($"{path}/x2", Body(path, "x2"))).StatusCode);
    }

    // Prices are sent as raw JSON, so the numbers reach the API exactly as written.
    private static StringContent ProductJson(string priceField) => new(
        $$"""{ "id": "p1", "name": "Mug", "description": "A mug", {{priceField}} "stockQuantity": 1, "createdAt": "now" }""",
        Encoding.UTF8, "application/json");

    [Theory]
    [InlineData("\"price\": -5,")]
    [InlineData("\"price\": -0.01,")]
    [InlineData("\"price\": 2.555,")]
    [InlineData("\"price\": 10000000000000000,")] // One digit too many for numeric(18,2).
    [InlineData("")] // Missing: must not quietly become a free product.
    public async Task CreateProduct_Returns400_AndSavesNothing_ForABadPrice(string priceField)
    {
        var response = await _client.PostAsync("/product", ProductJson(priceField));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync("/product/p1")).StatusCode);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("0.01")]
    [InlineData("2.500")] // Trailing zeros don't change the value.
    [InlineData("9999999999999999.99")]
    public async Task CreateProduct_AcceptsAValidPrice(string price)
    {
        var response = await _client.PostAsync("/product", ProductJson($"\"price\": {price},"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var saved = await _client.GetFromJsonAsync<JsonElement>("/product/p1");
        Assert.Equal(decimal.Parse(price, CultureInfo.InvariantCulture), saved.GetProperty("price").GetDecimal());
    }

    [Fact]
    public async Task UpdateProduct_Returns400_AndKeepsTheOldPrice_ForABadPrice()
    {
        await _client.PostAsJsonAsync("/product", TestData.Product(price: 2.5m));

        var response = await _client.PutAsync("/product/p1", ProductJson("\"price\": -5,"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var saved = await _client.GetFromJsonAsync<JsonElement>("/product/p1");
        Assert.Equal(2.5m, saved.GetProperty("price").GetDecimal());
    }

    [Fact]
    public async Task Product_Returns400_ForNegativeStock()
    {
        var product = TestData.Product(stock: -1);
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PostAsJsonAsync("/product", product)).StatusCode);

        await _client.PostAsJsonAsync("/product", TestData.Product(stock: 5));
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PutAsJsonAsync("/product/p1", product)).StatusCode);
        Assert.Equal(5, await Stock("p1"));
    }

    private async Task<int> Stock(string productId) =>
        (await _client.GetFromJsonAsync<JsonElement>($"/product/{productId}")).GetProperty("stockQuantity").GetInt32();

    private async Task SeedStock(int p1, int p2)
    {
        await _client.PostAsJsonAsync("/customer", TestData.Customer());
        await _client.PostAsJsonAsync("/product", TestData.Product("p1", stock: p1));
        await _client.PostAsJsonAsync("/product", TestData.Product("p2", stock: p2));
    }

    private Task<HttpResponseMessage> Order(params (string ProductId, int Quantity)[] items) =>
        _client.PostAsJsonAsync("/order", new
        {
            customerId = "c1",
            items = items.Select(i => new { productId = i.ProductId, quantity = i.Quantity })
        });

    private async Task AssertOrderRejected(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(0, (await _client.GetFromJsonAsync<JsonElement>("/order?customerId=c1")).GetArrayLength());
    }

    [Fact]
    public async Task Order_ReducesStock_DownToZero()
    {
        await SeedStock(p1: 5, p2: 2);

        Assert.Equal(HttpStatusCode.Created, (await Order(("p1", 3), ("p2", 2))).StatusCode);

        Assert.Equal(2, await Stock("p1"));
        Assert.Equal(0, await Stock("p2"));
    }

    [Fact]
    public async Task Order_Returns409_WhenStockIsTooLow()
    {
        await SeedStock(p1: 1, p2: 0);

        await AssertOrderRejected(await Order(("p1", 2)));

        Assert.Equal(1, await Stock("p1"));
    }

    [Fact]
    public async Task Order_LeavesAllStockAlone_WhenOneProductIsShort()
    {
        await SeedStock(p1: 5, p2: 1);

        await AssertOrderRejected(await Order(("p1", 3), ("p2", 2)));

        Assert.Equal(5, await Stock("p1"));
        Assert.Equal(1, await Stock("p2"));
    }

    [Fact]
    public async Task Order_CountsTheSameProductListedTwice()
    {
        await SeedStock(p1: 5, p2: 0);

        await AssertOrderRejected(await Order(("p1", 3), ("p1", 3)));

        Assert.Equal(5, await Stock("p1"));
    }

    // Stock starts at 5 and 2; the order takes 3 and 2.
    private async Task<string> PlaceOrder()
    {
        await SeedStock(p1: 5, p2: 2);
        var response = await Order(("p1", 3), ("p2", 2));
        var order = await response.Content.ReadFromJsonAsync<JsonElement>();
        return $"/order/{order.GetProperty("id").GetString()}";
    }

    private async Task<HttpStatusCode> SetStatus(string orderUrl, string status) =>
        (await _client.PutAsJsonAsync($"{orderUrl}/status", new { status })).StatusCode;

    private async Task AssertStatus(string orderUrl, string expected) =>
        Assert.Equal(expected,
            (await _client.GetFromJsonAsync<JsonElement>(orderUrl)).GetProperty("status").GetString());

    [Theory]
    [InlineData("Pending")]
    [InlineData("Processing")]
    public async Task Cancel_PutsTheStockBack_BeforeShipping(string statusBefore)
    {
        var order = await PlaceOrder();
        await SetStatus(order, statusBefore);

        Assert.Equal(HttpStatusCode.NoContent, await SetStatus(order, "Cancelled"));

        await AssertStatus(order, "Cancelled");
        Assert.Equal(5, await Stock("p1"));
        Assert.Equal(2, await Stock("p2"));
    }

    [Fact]
    public async Task Cancel_Twice_PutsTheStockBackOnce()
    {
        var order = await PlaceOrder();

        Assert.Equal(HttpStatusCode.NoContent, await SetStatus(order, "Cancelled"));
        Assert.Equal(HttpStatusCode.NoContent, await SetStatus(order, "Cancelled"));

        Assert.Equal(5, await Stock("p1"));
        Assert.Equal(2, await Stock("p2"));
    }

    [Theory]
    [InlineData("Shipped", "Cancelled")]
    [InlineData("Delivered", "Cancelled")]
    [InlineData("Delivered", "Pending")]
    public async Task Status_Returns409_WhenTheChangeIsNotAllowed(string from, string to)
    {
        var order = await PlaceOrder();
        await SetStatus(order, from);

        Assert.Equal(HttpStatusCode.Conflict, await SetStatus(order, to));

        await AssertStatus(order, from);
        Assert.Equal(2, await Stock("p1"));
        Assert.Equal(0, await Stock("p2"));
    }

    [Fact]
    public async Task CancelledOrder_CannotBeReopened()
    {
        var order = await PlaceOrder();
        await SetStatus(order, "Cancelled");

        Assert.Equal(HttpStatusCode.Conflict, await SetStatus(order, "Shipped"));

        await AssertStatus(order, "Cancelled");
        Assert.Equal(5, await Stock("p1"));
    }

    [Theory]
    [InlineData("/customer/nope")]
    [InlineData("/product/nope")]
    [InlineData("/order/nope")]
    public async Task Get_Returns404_WhenMissing(string url)
    {
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task Order_IsCreatedAndListedForItsCustomer()
    {
        var order = await CreateOrder();

        Assert.Equal(5, order.GetProperty("totalAmount").GetDouble());
        Assert.Equal("Pending", order.GetProperty("status").GetString());

        var orders = await _client.GetFromJsonAsync<JsonElement>("/order?customerId=c1");
        Assert.Equal(1, orders.GetArrayLength());
        Assert.Equal("p1", orders[0].GetProperty("items")[0].GetProperty("productId").GetString());
    }

    [Fact]
    public async Task Order_Returns400_WhenItHasNoItemsOrNoQuantity()
    {
        await _client.PostAsJsonAsync("/customer", TestData.Customer());
        await _client.PostAsJsonAsync("/product", TestData.Product());

        var empty = await _client.PostAsJsonAsync("/order", new { customerId = "c1", items = Array.Empty<object>() });
        var zero = await _client.PostAsJsonAsync("/order",
            new { customerId = "c1", items = new[] { new { productId = "p1", quantity = 0 } } });

        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, zero.StatusCode);
    }

    [Fact]
    public async Task OrderStatus_CanBeUpdated()
    {
        var url = $"/order/{(await CreateOrder()).GetProperty("id").GetString()}";

        Assert.Equal(HttpStatusCode.NoContent, (await _client.PutAsJsonAsync($"{url}/status", new { status = "Shipped" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PutAsJsonAsync($"{url}/status", new { status = "Lost" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.PutAsJsonAsync("/order/nope/status", new { status = "Shipped" })).StatusCode);
        Assert.Equal("Shipped", (await _client.GetFromJsonAsync<JsonElement>(url)).GetProperty("status").GetString());
    }
}
