using ezybuy.Auth;
using ezybuy.DTOs;
using ezybuy.services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ezybuy.Controllers;

[ApiController]
[AllowAnonymous]
[EnableRateLimiting(AuthRateLimits.PerAddressPolicy)]
[Route("[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly TokenService _tokenService;
    private readonly AuthRateLimits _rateLimits;

    public AuthController(IAuthService authService, TokenService tokenService, AuthRateLimits rateLimits)
    {
        _authService = authService;
        _tokenService = tokenService;
        _rateLimits = rateLimits;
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
        // Before the password check, so a blocked guess never finds out if it was right.
        using var lease = _rateLimits.TryLogin(HttpContext, AuthService.Normalize(request.Email));
        if (!lease.IsAcquired)
        {
            AuthRateLimits.SetRetryAfter(Response, lease);
            return StatusCode(StatusCodes.Status429TooManyRequests, AuthRateLimits.TooManyAttempts);
        }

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
