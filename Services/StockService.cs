using System.Text.Json;
using TradingSimulator.Api.Data;
using TradingSimulator.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace TradingSimulator.Api.Services;

public class StockService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _config;
    private readonly AppDbContext _context;

    public StockService(HttpClient httpClient, IConfiguration config, AppDbContext context)
    {
        _httpClient = httpClient;
        _config = config;
        _context = context;
    }

    public async Task<Stock?> GetOrRefreshStock(string symbol)
    {
        symbol = symbol.ToUpper();
        var apiKey = _config["Finnhub:ApiKey"];

        var url = $"https://finnhub.io/api/v1/quote?symbol={symbol}&token={apiKey}";
        var response = await _httpClient.GetAsync(url);

        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        var json = await response.Content.ReadAsStringAsync();
        var data = JsonSerializer.Deserialize<FinnhubQuoteResponse>(json);

        if (data == null || data.c == 0)
        {
            return null; // symbol not found or no data
        }

        var stock = await _context.Stocks.FirstOrDefaultAsync(s => s.Symbol == symbol);

        if (stock == null)
        {
            stock = new Stock
            {
                Symbol = symbol,
                CompanyName = symbol, // Finnhub free tier quote endpoint doesn't return company name
                LastKnownPrice = (decimal)data.c,
                LastUpdated = DateTime.UtcNow
            };
            _context.Stocks.Add(stock);
        }
        else
        {
            stock.LastKnownPrice = (decimal)data.c;
            stock.LastUpdated = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();
        return stock;
    }
}

public class FinnhubQuoteResponse
{
    public double c { get; set; } // current price
    public double h { get; set; } // high
    public double l { get; set; } // low
    public double o { get; set; } // open
    public double pc { get; set; } // previous close
}