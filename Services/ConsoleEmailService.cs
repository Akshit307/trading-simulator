namespace TradingSimulator.Api.Services;

public class ConsoleEmailService : IEmailService
{
    private readonly ILogger<ConsoleEmailService> _logger;

    public ConsoleEmailService(ILogger<ConsoleEmailService> logger)
    {
        _logger = logger;
    }

    public Task SendEmailAsync(string toEmail, string subject, string body)
    {
        _logger.LogInformation("=== EMAIL (stub) ===\nTo: {To}\nSubject: {Subject}\nBody: {Body}", toEmail, subject, body);
        return Task.CompletedTask;
    }
}