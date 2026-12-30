using ezybuy.services;

namespace EzyBuy.Tests.Services;

public class CustomerServiceTests : IDisposable
{
    private readonly TestDatabase _db = new();

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task CreateCustomer_SavesTheCustomer()
    {
        using (var context = _db.NewContext())
            await new CustomerService(context).CreateCustomer(TestData.Customer());

        using var check = _db.NewContext();
        var saved = await new CustomerService(check).GetCustomerById("c1");
        Assert.NotNull(saved);
        Assert.Equal("Ada", saved.Name);
        Assert.Equal("ada@example.com", saved.Email);
    }

    [Fact]
    public async Task GetCustomerById_ReturnsNull_WhenMissing()
    {
        using var context = _db.NewContext();
        Assert.Null(await new CustomerService(context).GetCustomerById("nope"));
    }

    [Fact]
    public async Task GetAllCustomers_ReturnsEveryCustomer()
    {
        using var context = _db.NewContext();
        var service = new CustomerService(context);
        await service.CreateCustomer(TestData.Customer("c1"));
        await service.CreateCustomer(TestData.Customer("c2"));

        var ids = (await service.GetAllCustomers()).Select(c => c.Id).Order();
        Assert.Equal(["c1", "c2"], ids);
    }

    [Fact]
    public async Task UpdateCustomer_SavesEveryField()
    {
        using (var context = _db.NewContext())
            await new CustomerService(context).CreateCustomer(TestData.Customer());

        var changed = TestData.Customer(name: "Bea");
        changed.Email = "bea@example.com";
        changed.PhoneNumber = "456";
        changed.Address = "2 High St";
        using (var context = _db.NewContext())
            Assert.True(await new CustomerService(context).UpdateCustomer(changed));

        using var check = _db.NewContext();
        Assert.Equivalent(changed, await new CustomerService(check).GetCustomerById("c1"), strict: true);
    }

    [Fact]
    public async Task UpdateCustomer_ReturnsFalse_WhenMissing()
    {
        using var context = _db.NewContext();
        Assert.False(await new CustomerService(context).UpdateCustomer(TestData.Customer("nope")));
    }
}
