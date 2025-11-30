namespace Server.Models.DTOs;

public class StatisticsResponse
{
    public int TotalAds { get; set; }
    public decimal TotalCost { get; set; }
    public decimal AverageCost { get; set; }
    public List<CategoryStatistics> CategoryStatistics { get; set; } = new();
    public List<CostRangeStatistics> CostRangeStatistics { get; set; } = new();
}

public class CategoryStatistics
{
    public string CategoryName { get; set; } = string.Empty;
    public int AdCount { get; set; }
    public decimal TotalCost { get; set; }
    public decimal AverageCost { get; set; }
}

public class CostRangeStatistics
{
    public string Range { get; set; } = string.Empty;
    public int AdCount { get; set; }
}

