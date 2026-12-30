using Microsoft.AspNetCore.Mvc;
using ezybuy.models;
using ezybuy.services;

namespace ezybuy.Controllers;


[ApiController]
[Route("[controller]")]
public class CustomerController : ControllerBase
{
    private readonly ICustomerService _customerService;

    public CustomerController(ICustomerService customerService)
    {
        _customerService = customerService;
    }

    [HttpPost]
    public async Task<IActionResult> CreateCustomer([FromBody] CustomerModel customer)
    {
        if (await _customerService.GetCustomerById(customer.Id) != null)
        {
            return Conflict($"Customer '{customer.Id}' already exists.");
        }

        await _customerService.CreateCustomer(customer);
        return CreatedAtAction(nameof(GetCustomerById), new { customerId = customer.Id }, customer);
    }

    [HttpGet("{customerId}")]
    public async Task<IActionResult> GetCustomerById(string customerId)
    {
        var customer = await _customerService.GetCustomerById(customerId);
        if (customer == null)
        {
            return NotFound();
        }
        return Ok(customer);
    }

    [HttpGet]
    public async Task<IActionResult> GetAllCustomers()  
    {
        var customers = await _customerService.GetAllCustomers();
        return Ok(customers);
    }

    [HttpPut("{customerId}")]
    public async Task<IActionResult> UpdateCustomer(string customerId, [FromBody] CustomerModel customer)
    {
        if (customerId != customer.Id)
        {
            return BadRequest("The id in the URL must match the id in the body.");
        }

        if (!await _customerService.UpdateCustomer(customer))
        {
            return NotFound();
        }

        return NoContent();
    }
}
