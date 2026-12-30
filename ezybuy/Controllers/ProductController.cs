using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ezybuy.Auth;
using ezybuy.models;
using ezybuy.services;

namespace ezybuy.Controllers;


[ApiController]
[Route("[controller]")]
public class ProductController : ControllerBase
{
    private readonly IProductService _productService;

    public ProductController(IProductService productService)
    {
        _productService = productService;
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpPost]
    public async Task<IActionResult> CreateProduct([FromBody] ProductModel product)
    {
        if (await _productService.GetProductById(product.Id) != null)
        {
            return Conflict($"Product '{product.Id}' already exists.");
        }

        await _productService.CreateProduct(product);
        return CreatedAtAction(nameof(GetProductById), new { productId = product.Id }, product);
    }

    [AllowAnonymous]
    [HttpGet("{productId}")]
    public async Task<IActionResult> GetProductById(string productId)
    {
        var product = await _productService.GetProductById(productId);
        if (product == null)
        {
            return NotFound();
        }
        return Ok(product);
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> GetAllProducts()  
    {
        var products = await _productService.GetAllProducts();
        return Ok(products);
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpPut("{productId}")]
    public async Task<IActionResult> UpdateProduct(string productId, [FromBody] ProductModel product)
    {
        if (productId != product.Id)
        {
            return BadRequest("The id in the URL must match the id in the body.");
        }

        if (!await _productService.UpdateProduct(product))
        {
            return NotFound();
        }

        return NoContent();
    }
}
