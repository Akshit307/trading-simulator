namespace TradingSimulator.Api.Models;

public class User
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public decimal CashBalance { get; set; } = 100000m; // starting fake cash
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<Holding> Holdings { get; set; } = new();
    public List<Transaction> Transactions { get; set; } = new();
}