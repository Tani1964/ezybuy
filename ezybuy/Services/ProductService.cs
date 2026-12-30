using ezybuy.models;
using Microsoft.EntityFrameworkCore;
using ezybuy.Data;

namespace ezybuy.services;

public interface IProductService
{
    Task<ProductModel> CreateProduct(ProductModel product);
    Task<ProductModel?> GetProductById(string productId);
    Task<List<ProductModel>> GetAllProducts();
    Task<bool> UpdateProduct(ProductModel product);
}

public class ProductService : IProductService
{
    private readonly AppDbContext _context;

    public ProductService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<ProductModel> CreateProduct(ProductModel product)
    {
        _context.Products.Add(product);

        await _context.SaveChangesAsync();

        return product;
    }

    public async Task<ProductModel?> GetProductById(string productId)
    {
        return await _context.Products
            .FirstOrDefaultAsync(p => p.Id == productId);
    }

    public async Task<List<ProductModel>> GetAllProducts()
    {
        return await _context.Products.ToListAsync();
    }

    public async Task<bool> UpdateProduct(ProductModel product)
    {
        var existingProduct = await GetProductById(product.Id);

        if (existingProduct == null)
        {
            return false;
        }

        existingProduct.Name = product.Name;
        existingProduct.Description = product.Description;
        existingProduct.Price = product.Price;
        existingProduct.StockQuantity = product.StockQuantity;
        existingProduct.CreatedAt = product.CreatedAt;

        await _context.SaveChangesAsync();

        return true;
    }
}
