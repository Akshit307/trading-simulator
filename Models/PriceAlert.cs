namespace TradingSimulator.Api.Models;

public enum AlertType
{
    StopLoss,     // notify if price drops below threshold
    ProfitTarget  // notify if price rises above threshold
}

public class PriceAlert
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public int StockId { get; set; }
    public Stock Stock { get; set; } = null!;
    public AlertType Type { get; set; }
    public decimal ThresholdPrice { get; set; }
    public bool Triggered { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}