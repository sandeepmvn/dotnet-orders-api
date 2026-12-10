using Microsoft.EntityFrameworkCore;
using OrdersApi.Contracts;
using OrdersApi.Models;

namespace OrdersApi.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Order>().Ignore(o => o.Total);
        modelBuilder.Entity<Customer>()
            .HasMany(c => c.Orders)
            .WithOne()
            .HasForeignKey(o => o.CustomerId);
    }

    // Seed a few rows so the API has something to return on first run.
    public static void Seed(AppDbContext db)
    {
        if (db.Customers.Any()) return;

        var now = DateTime.UtcNow;
        db.Customers.AddRange(
            new Customer { Name = "Alice Johnson", Email = "alice@example.com" },
            new Customer { Name = "Bob Smith", Email = "bob@example.com" },
            new Customer { Name = "Carol Lee", Email = "carol@example.com" });
        db.SaveChanges();

        var ids = db.Customers.OrderBy(c => c.Id).Select(c => c.Id).ToList();
        db.Orders.AddRange(
            new Order { CustomerId = ids[0], Product = "Laptop", Quantity = 1, UnitPrice = 1200m, Status = OrderStatus.Delivered, CreatedAt = now.AddDays(-10) },
            new Order { CustomerId = ids[0], Product = "Mouse", Quantity = 2, UnitPrice = 25m, Status = OrderStatus.Shipped, CreatedAt = now.AddDays(-3) },
            new Order { CustomerId = ids[1], Product = "Monitor", Quantity = 2, UnitPrice = 300m, Status = OrderStatus.Pending, CreatedAt = now.AddDays(-1) },
            new Order { CustomerId = ids[2], Product = "Keyboard", Quantity = 1, UnitPrice = 80m, Status = OrderStatus.Cancelled, CreatedAt = now.AddDays(-5) });
        db.SaveChanges();
    }
}
