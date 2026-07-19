using TradingSimulator.Api.Models;

namespace TradingSimulator.Api.DTOs;

public class CreateAlertDto
{
    public string Symbol { get; set; } = string.Empty;
    public AlertType Type { get; set; } // 0 = StopLoss, 1 = ProfitTarget
    public decimal ThresholdPrice { get; set; }
}