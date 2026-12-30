using ezybuy.models;
using ezybuy.Interfaces;
using ezybuy.Data;
using Microsoft.EntityFrameworkCore;

namespace ezybuy.services;

public interface IOrderService
{
    Task<OrderModel> CreateOrder(string customerId, List<OrderItemModel> orderItems);
    Task<OrderModel?> GetOrderById(string orderId);
    Task<List<OrderModel>> GetOrdersByCustomerId(string customerId);
    Task<bool> UpdateOrderStatus(string orderId, string status);
}

public class OrderService : IOrderService
{
    private readonly AppDbContext _context;

    public OrderService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<OrderModel> CreateOrder(string customerId, List<OrderItemModel> orderItems)
    {
        var order = new OrderModel
        {
            Id = Guid.NewGuid().ToString(),
            CustomerId = customerId,
            items = orderItems,
            TotalAmount = orderItems.Sum(item => item.UnitPrice * item.Quantity),
            Status = OrderStatus.Pending,
            CreatedAt = DateTime.UtcNow.ToString("o")
        };

        foreach (var item in order.items)
        {
            item.OrderId = order.Id;
        }

        // The items belong to the order, so this saves them too.
        _context.Orders.Add(order);

        await _context.SaveChangesAsync();

        return order;
    }

    public async Task<OrderModel?> GetOrderById(string orderId)
    {
        return await _context.Orders
            .FirstOrDefaultAsync(order => order.Id == orderId);
    }

    public async Task<List<OrderModel>> GetOrdersByCustomerId(string customerId)
    {
        return await _context.Orders
            .Where(order => order.CustomerId == customerId)
            .ToListAsync();
    }

    public async Task<bool> UpdateOrderStatus(string orderId, string status)
    {
        var order = await GetOrderById(orderId);

        // TryParse also accepts numbers such as "99", so check the value really exists.
        if (order == null
            || !Enum.TryParse(status, ignoreCase: true, out OrderStatus newStatus)
            || !Enum.IsDefined(newStatus))
        {
            return false;
        }

        order.Status = newStatus;

        await _context.SaveChangesAsync();

        return true;
    }
}
