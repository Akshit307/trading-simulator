using Microsoft.EntityFrameworkCore;
using TradingSimulator.Api.Models;

namespace TradingSimulator.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users { get; set; }
    public DbSet<Stock> Stocks { get; set; }
    public DbSet<Holding> Holdings { get; set; }
    public DbSet<Transaction> Transactions { get; set; }
    public DbSet<PriceAlert> PriceAlerts { get; set; }
}