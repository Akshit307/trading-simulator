using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TradingSimulator.Api.Data;
using TradingSimulator.Api.DTOs;
using TradingSimulator.Api.Models;
using TradingSimulator.Api.Services;

namespace TradingSimulator.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class TradeController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly StockService _stockService;

    public TradeController(AppDbContext context, StockService stockService)
    {
        _context = context;
        _stockService = stockService;
    }

    private int GetUserId()
    {
        return int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }

    [HttpPost("buy")]
    public async Task<IActionResult> Buy(TradeDto dto)
    {
        if (dto.Quantity <= 0)
        {
            return BadRequest("Quantity must be greater than zero.");
        }

        var userId = GetUserId();
        var user = await _context.Users.FindAsync(userId);
        if (user == null) return NotFound("User not found.");

        var stock = await _stockService.GetOrRefreshStock(dto.Symbol);
        if (stock == null)
        {
            return BadRequest($"Could not find price data for symbol '{dto.Symbol}'.");
        }

        var totalCost = stock.LastKnownPrice * dto.Quantity;

        if (user.CashBalance < totalCost)
        {
            return BadRequest($"Insufficient funds. Need {totalCost:C}, have {user.CashBalance:C}.");
        }

        // deduct cash
        user.CashBalance -= totalCost;

        // update or create holding
        var holding = await _context.Holdings
            .FirstOrDefaultAsync(h => h.UserId == userId && h.StockId == stock.Id);

        if (holding == null)
        {
            holding = new Holding
            {
                UserId = userId,
                StockId = stock.Id,
                Quantity = dto.Quantity,
                AverageBuyPrice = stock.LastKnownPrice
            };
            _context.Holdings.Add(holding);
        }
        else
        {
            // recalculate weighted average buy price
            var totalShares = holding.Quantity + dto.Quantity;
            var totalValue = (holding.Quantity * holding.AverageBuyPrice) + totalCost;
            holding.AverageBuyPrice = totalValue / totalShares;
            holding.Quantity = totalShares;
        }

        // log transaction
        _context.Transactions.Add(new Transaction
        {
            UserId = userId,
            StockId = stock.Id,
            Type = TransactionType.Buy,
            Quantity = dto.Quantity,
            PricePerUnit = stock.LastKnownPrice,
            TotalValue = totalCost
        });

        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = $"Bought {dto.Quantity} shares of {stock.Symbol} at {stock.LastKnownPrice:C} each.",
            totalCost,
            remainingCash = user.CashBalance
        });
    }

    [HttpPost("sell")]
    public async Task<IActionResult> Sell(TradeDto dto)
    {
        if (dto.Quantity <= 0)
        {
            return BadRequest("Quantity must be greater than zero.");
        }

        var userId = GetUserId();
        var user = await _context.Users.FindAsync(userId);
        if (user == null) return NotFound("User not found.");

        var stock = await _stockService.GetOrRefreshStock(dto.Symbol);
        if (stock == null)
        {
            return BadRequest($"Could not find price data for symbol '{dto.Symbol}'.");
        }

        var holding = await _context.Holdings
            .FirstOrDefaultAsync(h => h.UserId == userId && h.StockId == stock.Id);

        if (holding == null || holding.Quantity < dto.Quantity)
        {
            return BadRequest($"You don't own enough shares of {stock.Symbol} to sell {dto.Quantity}.");
        }

        var totalValue = stock.LastKnownPrice * dto.Quantity;

        // add cash back
        user.CashBalance += totalValue;

        // reduce or remove holding
        holding.Quantity -= dto.Quantity;
        if (holding.Quantity == 0)
        {
            _context.Holdings.Remove(holding);
        }

        // log transaction
        _context.Transactions.Add(new Transaction
        {
            UserId = userId,
            StockId = stock.Id,
            Type = TransactionType.Sell,
            Quantity = dto.Quantity,
            PricePerUnit = stock.LastKnownPrice,
            TotalValue = totalValue
        });

        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = $"Sold {dto.Quantity} shares of {stock.Symbol} at {stock.LastKnownPrice:C} each.",
            totalValue,
            remainingCash = user.CashBalance
        });
    }
}