namespace Server.Models.DTOs;

public class AdUpdateRequest
{
    public string? Title { get; set; }
    public string? Description { get; set; }
    public decimal? Cost { get; set; }
    public int? CategoryId { get; set; }
    public List<PhotoRequest>? Photos { get; set; }
}

