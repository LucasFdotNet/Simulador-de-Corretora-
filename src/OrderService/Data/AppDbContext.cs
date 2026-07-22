using Microsoft.EntityFrameworkCore;

namespace OrderService.Data;

public class Order
{
    public Guid Id { get; set; }
    public string ClientId { get; set; } = string.Empty;
    public string Ticker { get; set; } = string.Empty;
    public string Side { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal Price { get; set; }
    public string Status { get; set; } = "PENDING"; // PENDING, EXECUTED, REJECTED
}

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Order> Orders => Set<Order>();
}