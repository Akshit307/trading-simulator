
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TradingSimulator.Api.Data;
using TradingSimulator.Api.Services;

namespace TradingSimulator.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PortfolioController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly StockService _stockService;

    public PortfolioController(AppDbContext context, StockService stockService)
    {
        _context = context;
        _stockService = stockService;
    }

    private int GetUserId()
    {
        return int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }

    [HttpGet]
    public async Task<IActionResult> GetPortfolio()
    {
        var userId = GetUserId();
        var user = await _context.Users.FindAsync(userId);
        if (user == null) return NotFound("User not found.");

        var holdings = await _context.Holdings
            .Include(h => h.Stock)
            .Where(h => h.UserId == userId)
            .ToListAsync();

        var holdingsView = new List<object>();
        decimal totalHoldingsValue = 0;
        decimal totalUnrealizedPL = 0;

        foreach (var h in holdings)
        {
            // refresh price so it's current, not stale
            var freshStock = await _stockService.GetOrRefreshStock(h.Stock.Symbol) ?? h.Stock;

            var currentValue = freshStock.LastKnownPrice * h.Quantity;
            var costBasis = h.AverageBuyPrice * h.Quantity;
            var unrealizedPL = currentValue - costBasis;
            var unrealizedPLPercent = costBasis == 0 ? 0 : (unrealizedPL / costBasis) * 100;

            totalHoldingsValue += currentValue;
            totalUnrealizedPL += unrealizedPL;

            holdingsView.Add(new
            {
                symbol = freshStock.Symbol,
                quantity = h.Quantity,
                averageBuyPrice = h.AverageBuyPrice,
                currentPrice = freshStock.LastKnownPrice,
                currentValue,
                unrealizedPL,
                unrealizedPLPercent = Math.Round(unrealizedPLPercent, 2)
            });
        }

        var totalPortfolioValue = user.CashBalance + totalHoldingsValue;

        return Ok(new
        {
            cashBalance = user.CashBalance,
            holdingsValue = totalHoldingsValue,
            totalPortfolioValue,
            totalUnrealizedPL,
            holdings = holdingsView
        });
    }

    [HttpGet("history")]
    public async Task<IActionResult> GetHistory()
    {
        var userId = GetUserId();

        var transactions = await _context.Transactions
            .Include(t => t.Stock)
            .Where(t => t.UserId == userId)
            .OrderByDescending(t => t.Timestamp)
            .Select(t => new
            {
                symbol = t.Stock.Symbol,
                type = t.Type.ToString(),
                quantity = t.Quantity,
                pricePerUnit = t.PricePerUnit,
                totalValue = t.TotalValue,
                timestamp = t.Timestamp
            })
            .ToListAsync();

        return Ok(transactions);
    }
}