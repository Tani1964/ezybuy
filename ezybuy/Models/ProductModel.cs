using ezybuy.Interfaces;

namespace ezybuy.models;

public class ProductModel : IProduct
{
    public required string Id { get; set; }
    public required string Name { get; set; }
    public required string Description { get; set; }
    public decimal Price { get; set; }
    public int StockQuantity { get; set; }
    public required string CreatedAt { get; set; }
}