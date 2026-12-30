using Microsoft.AspNetCore.Mvc;
using ezybuy.Auth;
using ezybuy.Interfaces;
using ezybuy.DTOs;
using ezybuy.models;
using ezybuy.services;

namespace ezybuy.Controllers;

[ApiController]
[Route("[controller]")]
public class OrderController : ControllerBase
{
    private readonly IOrderService _orderService;
    private readonly ICustomerService _customerService;
    private readonly IProductService _productService;

    public OrderController(
        IOrderService orderService,
        ICustomerService customerService,
        IProductService productService)
    {
        _orderService = orderService;
        _customerService = customerService;
        _productService = productService;
    }

    [HttpPost]
    public async Task<IActionResult> CreateOrder([FromBody] CreateOrderRequest request)
    {
        // Checked before looking the customer up, so the answer reveals nothing about them.
        if (!User.CanAccess(request.CustomerId))
        {
            return Forbid();
        }

        if (await _customerService.GetCustomerById(request.CustomerId) == null)
        {
            return BadRequest($"Customer '{request.CustomerId}' does not exist.");
        }

        var orderItems = new List<OrderItemModel>();
        foreach (var item in request.Items)
        {
            var product = await _productService.GetProductById(item.ProductId);
            if (product == null)
            {
                return BadRequest($"Product '{item.ProductId}' does not exist.");
            }

            orderItems.Add(new OrderItemModel
            {
                OrderId = string.Empty, // OrderService sets this once the order has an id.
                ProductId = product.Id,
                Quantity = item.Quantity,
                UnitPrice = product.Price // Never trust a price sent by the client.
            });
        }

        try
        {
            var order = await _orderService.CreateOrder(request.CustomerId, orderItems);
            return CreatedAtAction(nameof(GetOrderById), new { orderId = order.Id }, order);
        }
        catch (InsufficientStockException ex)
        {
            return Conflict(ex.Message);
        }
    }

    [HttpGet("{orderId}")]
    public async Task<IActionResult> GetOrderById(string orderId)
    {
        var order = await _orderService.GetOrderById(orderId);
        // The same answer for "missing" and "not yours", so ids can't be probed.
        if (order == null || !User.CanAccess(order.CustomerId))
        {
            return NotFound();
        }
        return Ok(order);
    }

    // GET /order?customerId=c1
    [HttpGet]
    public async Task<IActionResult> GetOrdersByCustomerId([FromQuery] string customerId)
    {
        if (!User.CanAccess(customerId))
        {
            return Forbid();
        }

        return Ok(await _orderService.GetOrdersByCustomerId(customerId));
    }

    [HttpPut("{orderId}/status")]
    public async Task<IActionResult> UpdateOrderStatus(string orderId, [FromBody] UpdateOrderStatusRequest request)
    {
        var order = await _orderService.GetOrderById(orderId);
        if (order == null || !User.CanAccess(order.CustomerId))
        {
            return NotFound();
        }

        // Customers may cancel their order; only admins may move it along.
        var isCancel = string.Equals(request.Status, nameof(OrderStatus.Cancelled), StringComparison.OrdinalIgnoreCase);
        if (!isCancel && !User.IsInRole(Roles.Admin))
        {
            return Forbid();
        }

        return await _orderService.UpdateOrderStatus(orderId, request.Status) switch
        {
            UpdateStatusResult.Updated => NoContent(),
            UpdateStatusResult.OrderNotFound => NotFound(),
            UpdateStatusResult.InvalidStatus => BadRequest($"'{request.Status}' is not a valid order status."),
            _ => Conflict($"This order cannot be changed to '{request.Status}'.")
        };
    }
}
