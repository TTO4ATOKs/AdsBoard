namespace Server.Models.DTOs;

public class AdCreateRequest
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Cost { get; set; }
    public int CategoryId { get; set; }
    public List<PhotoRequest> Photos { get; set; } = new();
}

public class PhotoRequest
{
    public string ImageData { get; set; } = string.Empty; // Base64 or empty if ImageUrl is used
    public string ImageUrl { get; set; } = string.Empty; // URL to image from internet
    public string FileName { get; set; } = string.Empty;
}

