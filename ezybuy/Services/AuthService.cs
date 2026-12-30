using ezybuy.Auth;
using ezybuy.Data;
using ezybuy.DTOs;
using ezybuy.models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ezybuy.services;

public interface IAuthService
{
    Task<CustomerModel?> Register(RegisterRequest request);
    Task<UserModel?> CheckLogin(string email, string password);
    Task<bool> MakeAdmin(string email);
}

public class AuthService : IAuthService
{
    private static readonly PasswordHasher<UserModel> Hasher = new();
    private static readonly string UnusedHash = Hasher.HashPassword(null!, Guid.NewGuid().ToString());

    private readonly AppDbContext _context;

    public AuthService(AppDbContext context)
    {
        _context = context;
    }

    // Creates the customer and their login together. Returns null if the email is taken.
    public async Task<CustomerModel?> Register(RegisterRequest request)
    {
        var email = Normalize(request.Email);
        if (await EmailIsTaken(email))
        {
            return null;
        }

        var customer = new CustomerModel
        {
            Id = Guid.NewGuid().ToString(),
            Name = request.Name,
            Email = email,
            PhoneNumber = request.PhoneNumber,
            Address = request.Address
        };

        _context.Customers.Add(customer);
        _context.Users.Add(new UserModel
        {
            Id = Guid.NewGuid().ToString(),
            Email = email,
            PasswordHash = Hasher.HashPassword(null!, request.Password),
            Role = Roles.Customer, // Never taken from the request.
            CustomerId = customer.Id
        });

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Someone registered the same email at the same moment; the unique index caught it.
            if (await EmailIsTaken(email))
            {
                return null;
            }
            throw;
        }

        return customer;
    }

    public async Task<UserModel?> CheckLogin(string email, string password)
    {
        var normalized = Normalize(email);
        var user = await _context.Users.FirstOrDefaultAsync(user => user.Email == normalized);

        // Check a hash even when the email is unknown. Otherwise the faster
        // answer would reveal which emails have an account.
        var result = Hasher.VerifyHashedPassword(null!, user?.PasswordHash ?? UnusedHash, password);

        return result == PasswordVerificationResult.Failed ? null : user;
    }

    public async Task<bool> MakeAdmin(string email)
    {
        var normalized = Normalize(email);
        var user = await _context.Users.FirstOrDefaultAsync(user => user.Email == normalized);
        if (user == null)
        {
            return false;
        }

        user.Role = Roles.Admin;
        await _context.SaveChangesAsync();
        return true;
    }

    private Task<bool> EmailIsTaken(string email) => _context.Users.AnyAsync(user => user.Email == email);

    private static string Normalize(string email) => email.Trim().ToLowerInvariant();
}
