namespace Server.Models.DTOs;

public class AdResponse
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Cost { get; set; }
    public DateTime PublicationDate { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string UserPhoneNumber { get; set; } = string.Empty;
    public int UserId { get; set; }
    public List<PhotoResponse> Photos { get; set; } = new();
}

public class PhotoResponse
{
    public int Id { get; set; }
    public string ImageData { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
}

