using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ezybuy.Auth;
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

    // Customers sign up through /auth/register instead.
    [Authorize(Roles = Roles.Admin)]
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
        // 404, not 403: a 403 would confirm that the customer exists.
        if (!User.CanAccess(customerId))
        {
            return NotFound();
        }

        var customer = await _customerService.GetCustomerById(customerId);
        if (customer == null)
        {
            return NotFound();
        }
        return Ok(customer);
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpGet]
    public async Task<IActionResult> GetAllCustomers()  
    {
        var customers = await _customerService.GetAllCustomers();
        return Ok(customers);
    }

    [HttpPut("{customerId}")]
    public async Task<IActionResult> UpdateCustomer(string customerId, [FromBody] CustomerModel customer)
    {
        if (!User.CanAccess(customerId))
        {
            return NotFound();
        }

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
