using Microsoft.EntityFrameworkCore;

namespace PortfolioService.Data;

public class Portfolio
{
    public string ClientId { get; set; } = string.Empty;
    public decimal Balance { get; set; }
    public List<Position> Positions { get; set; } = new();
}

public class Position
{
    public int Id { get; set; }
    public string Ticker { get; set; } = string.Empty;
    public int Quantity { get; set; }
}

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Portfolio> Portfolios => Set<Portfolio>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Portfolio>().HasKey(p => p.ClientId);
    }
}