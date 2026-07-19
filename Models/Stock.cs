namespace TradingSimulator.Api.Models;

public class Stock
{
    public int Id { get; set; }
    public string Symbol { get; set; } = string.Empty; // e.g. "AAPL"
    public string CompanyName { get; set; } = string.Empty;
    public decimal LastKnownPrice { get; set; }
    public DateTime LastUpdated { get; set; }
}