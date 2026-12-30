using System.ComponentModel.DataAnnotations;
using ezybuy.Interfaces;
using ezybuy.Validation;

namespace ezybuy.models;

public class ProductModel : IProduct
{
    public required string Id { get; set; }
    public required string Name { get; set; }
    public required string Description { get; set; }
    [Money]
    public required decimal Price { get; set; }
    [Range(0, int.MaxValue)]
    public int StockQuantity { get; set; }
    public required string CreatedAt { get; set; }
}