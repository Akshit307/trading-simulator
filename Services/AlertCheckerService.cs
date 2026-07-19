using Microsoft.EntityFrameworkCore;
using TradingSimulator.Api.Data;

namespace TradingSimulator.Api.Services;

public class AlertCheckerService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<AlertCheckerService> _logger;
    private readonly TimeSpan _checkInterval = TimeSpan.FromMinutes(5);

    public AlertCheckerService(IServiceProvider serviceProvider, ILogger<AlertCheckerService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CheckAlerts();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking price alerts.");
            }

            await Task.Delay(_checkInterval, stoppingToken);
        }
    }

    private async Task CheckAlerts()
    {
        using var scope = _serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var stockService = scope.ServiceProvider.GetRequiredService<StockService>();
        var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();

        var activeAlerts = await context.PriceAlerts
            .Include(a => a.Stock)
            .Include(a => a.User)
            .Where(a => !a.Triggered)
            .ToListAsync();

        if (!activeAlerts.Any()) return;

        _logger.LogInformation("Checking {Count} active alerts...", activeAlerts.Count);

        foreach (var alert in activeAlerts)
        {
            var freshStock = await stockService.GetOrRefreshStock(alert.Stock.Symbol);
            if (freshStock == null) continue;

            bool shouldTrigger = alert.Type == Models.AlertType.StopLoss
                ? freshStock.LastKnownPrice <= alert.ThresholdPrice
                : freshStock.LastKnownPrice >= alert.ThresholdPrice;

            if (shouldTrigger)
            {
                var subject = alert.Type == Models.AlertType.StopLoss
                    ? $"Stop-Loss Alert: {freshStock.Symbol} hit your threshold"
                    : $"Profit Target Hit: {freshStock.Symbol} reached your goal";

                var body = $"{freshStock.Symbol} is now at {freshStock.LastKnownPrice:C}, " +
                           $"which has crossed your {alert.Type} threshold of {alert.ThresholdPrice:C}.";

                await emailService.SendEmailAsync(alert.User.Email, subject, body);

                alert.Triggered = true;
                _logger.LogInformation("Alert {Id} triggered for {Email}", alert.Id, alert.User.Email);
            }
        }

        await context.SaveChangesAsync();
    }
}