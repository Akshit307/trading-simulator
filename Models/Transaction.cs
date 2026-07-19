namespace TradingSimulator.Api.Models;

public enum TransactionType
{
    Buy,
    Sell
}

public class Transaction
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public int StockId { get; set; }
    public Stock Stock { get; set; } = null!;
    public TransactionType Type { get; set; }
    public int Quantity { get; set; }
    public decimal PricePerUnit { get; set; }
    public decimal TotalValue { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}