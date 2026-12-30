using System.Security.Claims;
using ezybuy.Auth;
using ezybuy.Controllers;
using ezybuy.DTOs;
using ezybuy.models;
using ezybuy.services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace EzyBuy.Tests.Controllers;

public class OrderControllerTests
{
    private readonly Mock<IOrderService> _orders = new();
    private readonly Mock<ICustomerService> _customers = new();
    private readonly Mock<IProductService> _products = new();

    private OrderController Controller => new(_orders.Object, _customers.Object, _products.Object)
    {
        ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(TokenService.CustomerIdClaim, "c1")], "test"))
            }
        }
    };

    private static CreateOrderRequest Request(params string[] productIds) => new()
    {
        CustomerId = "c1",
        Items = productIds.Select(id => new CreateOrderItemRequest { ProductId = id, Quantity = 2 }).ToList()
    };

    private void VerifyNoOrderCreated() =>
        _orders.Verify(s => s.CreateOrder(It.IsAny<string>(), It.IsAny<List<OrderItemModel>>()), Times.Never);

    [Fact]
    public async Task CreateOrder_DoesNothing_WhenCustomerIsUnknown()
    {
        Assert.IsType<BadRequestObjectResult>(await Controller.CreateOrder(Request("p1")));
        VerifyNoOrderCreated();
    }

    [Fact]
    public async Task CreateOrder_DoesNothing_WhenAnyProductIsUnknown()
    {
        _customers.Setup(s => s.GetCustomerById("c1")).ReturnsAsync(TestData.Customer());
        _products.Setup(s => s.GetProductById("p1")).ReturnsAsync(TestData.Product());

        Assert.IsType<BadRequestObjectResult>(await Controller.CreateOrder(Request("p1", "nope")));
        VerifyNoOrderCreated();
    }

    [Fact]
    public async Task CreateOrder_UsesThePriceFromTheProduct()
    {
        List<OrderItemModel>? sent = null;
        _customers.Setup(s => s.GetCustomerById("c1")).ReturnsAsync(TestData.Customer());
        _products.Setup(s => s.GetProductById("p1")).ReturnsAsync(TestData.Product(price: 7m));
        _orders.Setup(s => s.CreateOrder("c1", It.IsAny<List<OrderItemModel>>()))
            .Callback<string, List<OrderItemModel>>((_, items) => sent = items)
            .ReturnsAsync(new OrderModel { Id = "o1", CustomerId = "c1", items = [], CreatedAt = "now" });

        Assert.IsType<CreatedAtActionResult>(await Controller.CreateOrder(Request("p1")));

        var item = Assert.Single(sent!);
        Assert.Equal(7m, item.UnitPrice);
        Assert.Equal(2, item.Quantity);
    }
}
