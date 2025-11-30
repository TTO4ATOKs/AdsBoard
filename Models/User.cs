namespace Server.Models;

public class User
{
    public int Id { get; set; }
    public string Login { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public UserRole Role { get; set; } = UserRole.Guest;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    public List<Ad> Ads { get; set; } = new();
}

public enum UserRole
{
    Guest = 0,
    User = 1,
    Administrator = 2
}

