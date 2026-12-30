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
    Task<UpdateStatusResult> UpdateOrderStatus(string orderId, string status);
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

        // Stock and order are saved together or not at all: leaving this method
        // before CommitAsync undoes everything done inside the transaction.
        await using var transaction = await _context.Database.BeginTransactionAsync();

        // Always taking products in the same order stops two orders deadlocking.
        foreach (var item in order.items.OrderBy(item => item.ProductId, StringComparer.Ordinal))
        {
            // The check and the change are one SQL statement, so two customers
            // can't both see the last item as available and both buy it.
            var updated = await _context.Products
                .Where(product => product.Id == item.ProductId && product.StockQuantity >= item.Quantity)
                .ExecuteUpdateAsync(set => set.SetProperty(
                    product => product.StockQuantity,
                    product => product.StockQuantity - item.Quantity));

            if (updated == 0)
            {
                throw new InsufficientStockException(item.ProductId);
            }
        }

        // The items belong to the order, so this saves them too.
        _context.Orders.Add(order);

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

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

    public async Task<UpdateStatusResult> UpdateOrderStatus(string orderId, string status)
    {
        // TryParse also accepts numbers such as "99", so check the value really exists.
        if (!Enum.TryParse(status, ignoreCase: true, out OrderStatus newStatus)
            || !Enum.IsDefined(newStatus))
        {
            return UpdateStatusResult.InvalidStatus;
        }

        var order = await _context.Orders
            .AsNoTracking()
            .FirstOrDefaultAsync(order => order.Id == orderId);

        if (order == null)
        {
            return UpdateStatusResult.OrderNotFound;
        }

        // Asking for the current status again is harmless: nothing to do.
        if (order.Status == newStatus)
        {
            return UpdateStatusResult.Updated;
        }

        if (!CanChangeStatus(order.Status, newStatus))
        {
            return UpdateStatusResult.NotAllowed;
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();

        // Only succeeds if the status is still the one we checked above, so two
        // requests at the same moment can't both cancel and restore stock twice.
        var updated = await _context.Orders
            .Where(o => o.Id == orderId && o.Status == order.Status)
            .ExecuteUpdateAsync(set => set.SetProperty(o => o.Status, newStatus));

        if (updated == 0)
        {
            return UpdateStatusResult.NotAllowed;
        }

        if (newStatus == OrderStatus.Cancelled)
        {
            // Same product order as CreateOrder, to avoid deadlocks.
            foreach (var item in order.items.OrderBy(item => item.ProductId, StringComparer.Ordinal))
            {
                await _context.Products
                    .Where(product => product.Id == item.ProductId)
                    .ExecuteUpdateAsync(set => set.SetProperty(
                        product => product.StockQuantity,
                        product => product.StockQuantity + item.Quantity));
            }
        }

        await transaction.CommitAsync();

        return UpdateStatusResult.Updated;
    }

    private static bool CanChangeStatus(OrderStatus from, OrderStatus to) => (from, to) switch
    {
        (OrderStatus.Cancelled, _) => false,
        (_, OrderStatus.Cancelled) => from is OrderStatus.Pending or OrderStatus.Processing,
        _ => to > from // Statuses are declared in order, so this means "forward only".
    };
}
