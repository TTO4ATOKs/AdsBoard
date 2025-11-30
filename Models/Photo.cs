namespace Server.Models;

public class Photo
{
    public int Id { get; set; }
    public string ImageData { get; set; } = string.Empty; // Base64 encoded image or empty if ImageUrl is used
    public string ImageUrl { get; set; } = string.Empty; // URL to image from internet
    public string FileName { get; set; } = string.Empty;
    public int AdId { get; set; }
    public Ad Ad { get; set; } = null!;
}

