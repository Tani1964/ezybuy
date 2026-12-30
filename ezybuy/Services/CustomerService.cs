using ezybuy.models;
using Microsoft.EntityFrameworkCore;
using ezybuy.Data;

namespace ezybuy.services;

public interface ICustomerService
{
    Task<CustomerModel> CreateCustomer(CustomerModel customer);
    Task<CustomerModel?> GetCustomerById(string customerId);
    Task<List<CustomerModel>> GetAllCustomers();
    Task<bool> UpdateCustomer(CustomerModel customer);
}

public class CustomerService : ICustomerService
{
    private readonly AppDbContext _context;

    public CustomerService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<CustomerModel> CreateCustomer(CustomerModel customer)
    {
        _context.Customers.Add(customer);

        await _context.SaveChangesAsync();

        return customer;
    }

    public async Task<CustomerModel?> GetCustomerById(string customerId)
    {
        return await _context.Customers
            .FirstOrDefaultAsync(c => c.Id == customerId);
    }

    public async Task<List<CustomerModel>> GetAllCustomers()
    {
        return await _context.Customers.ToListAsync();
    }

    public async Task<bool> UpdateCustomer(CustomerModel customer)
    {
        var existingCustomer = await GetCustomerById(customer.Id);

        if (existingCustomer == null)
        {
            return false;
        }

        existingCustomer.Name = customer.Name;
        existingCustomer.Email = customer.Email;
        existingCustomer.PhoneNumber = customer.PhoneNumber;
        existingCustomer.Address = customer.Address;

        await _context.SaveChangesAsync();

        return true;
    }
}