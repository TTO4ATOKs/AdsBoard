using System.Windows.Media.Imaging;
using System.IO;
using System.Linq;

namespace Client.Models;

public class Ad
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
    public List<Photo> Photos { get; set; } = new();
    
    public BitmapImage? FirstPhoto
    {
        get
        {
            if (Photos != null && Photos.Any())
            {
                try
                {
                    var photo = Photos.First();
                    
                    // If URL is provided, use it
                    if (!string.IsNullOrWhiteSpace(photo.ImageUrl))
                    {
                        var bitmap = new BitmapImage();
                        bitmap.BeginInit();
                        bitmap.UriSource = new Uri(photo.ImageUrl, UriKind.Absolute);
                        bitmap.CacheOption = BitmapCacheOption.OnLoad;
                        bitmap.EndInit();
                        bitmap.Freeze();
                        return bitmap;
                    }
                    
                    // Otherwise try Base64
                    if (!string.IsNullOrWhiteSpace(photo.ImageData))
                    {
                        var imageBytes = Convert.FromBase64String(photo.ImageData);
                        var bitmap = new BitmapImage();
                        bitmap.BeginInit();
                        bitmap.StreamSource = new MemoryStream(imageBytes);
                        bitmap.CacheOption = BitmapCacheOption.OnLoad;
                        bitmap.EndInit();
                        bitmap.Freeze();
                        return bitmap;
                    }
                }
                catch
                {
                    return null;
                }
            }
            return null;
        }
    }
}

public class Photo
{
    public int Id { get; set; }
    public string ImageData { get; set; } = string.Empty; // Base64
    public string ImageUrl { get; set; } = string.Empty; // URL to image from internet
    public string FileName { get; set; } = string.Empty;
}

