using ezybuy.Auth;
using ezybuy.DTOs;
using ezybuy.services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ezybuy.Controllers;

[ApiController]
[AllowAnonymous]
[Route("[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly TokenService _tokenService;

    public AuthController(IAuthService authService, TokenService tokenService)
    {
        _authService = authService;
        _tokenService = tokenService;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        var customer = await _authService.Register(request);
        if (customer == null)
        {
            return Conflict("An account with this email already exists.");
        }

        return CreatedAtAction(
            nameof(CustomerController.GetCustomerById), "Customer", new { customerId = customer.Id }, customer);
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var user = await _authService.CheckLogin(request.Email, request.Password);
        if (user == null)
        {
            // Don't say which one was wrong: that would reveal who has an account.
            return Unauthorized("Wrong email or password.");
        }

        var (token, expiresAt) = _tokenService.CreateToken(user);
        return Ok(new { token, expiresAt, customerId = user.CustomerId });
    }
}
