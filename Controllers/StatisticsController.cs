using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Server.Data;
using Server.Models;
using Server.Models.DTOs;

namespace Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class StatisticsController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public StatisticsController(ApplicationDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<StatisticsResponse>> GetStatistics([FromQuery] int userId)
    {
        var user = await _db.Users.FindAsync(userId);
        if (user == null || user.Role != UserRole.Administrator)
        {
            return Unauthorized(new { message = "Only administrators can view statistics" });
        }

        var ads = await _db.Ads.Include(a => a.Category).ToListAsync();

        var totalAds = ads.Count;
        var totalCost = ads.Sum(a => a.Cost);
        var averageCost = totalAds > 0 ? totalCost / totalAds : 0;

        var categoryStats = ads
            .GroupBy(a => a.Category.Name)
            .Select(g => new CategoryStatistics
            {
                CategoryName = g.Key,
                AdCount = g.Count(),
                TotalCost = g.Sum(a => a.Cost),
                AverageCost = g.Average(a => a.Cost)
            })
            .OrderByDescending(s => s.AdCount)
            .ToList();

        var costRanges = new[]
        {
            new { Min = 0m, Max = 100m, Label = "0-100" },
            new { Min = 100m, Max = 500m, Label = "100-500" },
            new { Min = 500m, Max = 1000m, Label = "500-1000" },
            new { Min = 1000m, Max = 5000m, Label = "1000-5000" },
            new { Min = 5000m, Max = decimal.MaxValue, Label = "5000+" }
        };

        var costRangeStats = costRanges
            .Select(range => new CostRangeStatistics
            {
                Range = range.Label,
                AdCount = ads.Count(a => a.Cost >= range.Min && a.Cost < range.Max)
            })
            .ToList();

        return Ok(new StatisticsResponse
        {
            TotalAds = totalAds,
            TotalCost = totalCost,
            AverageCost = averageCost,
            CategoryStatistics = categoryStats,
            CostRangeStatistics = costRangeStats
        });
    }
}
