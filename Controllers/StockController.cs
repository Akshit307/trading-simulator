using Microsoft.AspNetCore.Mvc;
using TradingSimulator.Api.Services;

namespace TradingSimulator.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class StocksController : ControllerBase
{
    private readonly StockService _stockService;

    public StocksController(StockService stockService)
    {
        _stockService = stockService;
    }

    [HttpGet("{symbol}")]
    public async Task<IActionResult> GetStock(string symbol)
    {
        var stock = await _stockService.GetOrRefreshStock(symbol);

        if (stock == null)
        {
            return NotFound($"Could not find stock data for symbol '{symbol}'.");
        }

        return Ok(stock);
    }
}