using System.ComponentModel.DataAnnotations;

namespace ezybuy.DTOs;

public class CreateOrderRequest
{
    public required string CustomerId { get; set; }

    [MinLength(1)]
    public required List<CreateOrderItemRequest> Items { get; set; }
}

public class CreateOrderItemRequest
{
    public required string ProductId { get; set; }

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }
}
