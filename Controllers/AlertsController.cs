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
public class AlertsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly StockService _stockService;

    public AlertsController(AppDbContext context, StockService stockService)
    {
        _context = context;
        _stockService = stockService;
    }

    private int GetUserId()
    {
        return int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }

    [HttpPost]
    public async Task<IActionResult> CreateAlert(CreateAlertDto dto)
    {
        var userId = GetUserId();

        var stock = await _stockService.GetOrRefreshStock(dto.Symbol);
        if (stock == null)
        {
            return BadRequest($"Could not find stock '{dto.Symbol}'.");
        }

        var alert = new PriceAlert
        {
            UserId = userId,
            StockId = stock.Id,
            Type = dto.Type,
            ThresholdPrice = dto.ThresholdPrice
        };

        _context.PriceAlerts.Add(alert);
        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = $"Alert set: {dto.Type} for {stock.Symbol} at {dto.ThresholdPrice:C}",
            alertId = alert.Id
        });
    }

    [HttpGet]
    public async Task<IActionResult> GetAlerts()
    {
        var userId = GetUserId();

        var alerts = await _context.PriceAlerts
            .Include(a => a.Stock)
            .Where(a => a.UserId == userId)
            .Select(a => new
            {
                a.Id,
                symbol = a.Stock.Symbol,
                type = a.Type.ToString(),
                a.ThresholdPrice,
                a.Triggered,
                a.CreatedAt
            })
            .ToListAsync();

        return Ok(alerts);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteAlert(int id)
    {
        var userId = GetUserId();

        var alert = await _context.PriceAlerts
            .FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId);

        if (alert == null) return NotFound("Alert not found.");

        _context.PriceAlerts.Remove(alert);
        await _context.SaveChangesAsync();

        return Ok(new { message = "Alert deleted." });
    }
}