using Microsoft.EntityFrameworkCore;
using ezybuy.models;

namespace ezybuy.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<CustomerModel> Customers { get; set; }
    public DbSet<ProductModel> Products { get; set; }
    public DbSet<OrderModel> Orders { get; set; }
    public DbSet<PaymentModel> Payments { get; set; }
    public DbSet<UserModel> Users { get; set; }

    // Every decimal in the app is money: store it exactly, with 2 decimal places.
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<decimal>().HavePrecision(18, 2);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Order items only exist as part of an order: they get their own table,
        // and EF saves and loads them together with the order.
        modelBuilder.Entity<OrderModel>().OwnsMany(order => order.items, item =>
        {
            item.ToTable("OrderItems");
            item.WithOwner().HasForeignKey(i => i.OrderId);
            item.Property<int>("Id");
            item.HasKey("Id");
        });

        modelBuilder.Entity<UserModel>(user =>
        {
            user.HasIndex(u => u.Email).IsUnique();
            user.HasOne<CustomerModel>().WithOne().HasForeignKey<UserModel>(u => u.CustomerId);
        });
    }
}