using ezybuy.services;

namespace EzyBuy.Tests.Services;

public class ProductServiceTests : IDisposable
{
    private readonly TestDatabase _db = new();

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task CreateProduct_SavesTheProduct()
    {
        using (var context = _db.NewContext())
            await new ProductService(context).CreateProduct(TestData.Product());

        using var check = _db.NewContext();
        Assert.Equivalent(TestData.Product(), await new ProductService(check).GetProductById("p1"), strict: true);
    }

    [Fact]
    public async Task GetProductById_ReturnsNull_WhenMissing()
    {
        using var context = _db.NewContext();
        Assert.Null(await new ProductService(context).GetProductById("nope"));
    }

    [Fact]
    public async Task GetAllProducts_ReturnsEveryProduct()
    {
        using var context = _db.NewContext();
        var service = new ProductService(context);
        await service.CreateProduct(TestData.Product("p1"));
        await service.CreateProduct(TestData.Product("p2"));

        var ids = (await service.GetAllProducts()).Select(p => p.Id).Order();
        Assert.Equal(["p1", "p2"], ids);
    }

    [Fact]
    public async Task UpdateProduct_SavesEveryField()
    {
        using (var context = _db.NewContext())
            await new ProductService(context).CreateProduct(TestData.Product());

        var changed = TestData.Product(price: 9.5f);
        changed.Name = "Cup";
        changed.Description = "A cup";
        changed.StockQuantity = 3;
        changed.CreatedAt = "2026-02-02T00:00:00Z";
        using (var context = _db.NewContext())
            Assert.True(await new ProductService(context).UpdateProduct(changed));

        using var check = _db.NewContext();
        Assert.Equivalent(changed, await new ProductService(check).GetProductById("p1"), strict: true);
    }

    [Fact]
    public async Task UpdateProduct_ReturnsFalse_WhenMissing()
    {
        using var context = _db.NewContext();
        Assert.False(await new ProductService(context).UpdateProduct(TestData.Product("nope")));
    }
}
