using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Server.Data;
using Server.Models;
using Server.Models.DTOs;

namespace Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AdsController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public AdsController(ApplicationDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<List<AdResponse>>> GetAds(
        [FromQuery] string? search,
        [FromQuery] int? categoryId,
        [FromQuery] decimal? minPrice,
        [FromQuery] decimal? maxPrice,
        [FromQuery] string? sortBy = "publicationDate",
        [FromQuery] string? sortOrder = "desc")
    {
        var query = _db.Ads
            .Include(a => a.Category)
            .Include(a => a.User)
            .Include(a => a.Photos)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchLower = search.ToLower();
            query = query.Where(a => 
                a.Description.ToLower().Contains(searchLower) || 
                a.Title.ToLower().Contains(searchLower) ||
                (a.User != null && a.User.Name.ToLower().Contains(searchLower)) ||
                (a.User != null && !string.IsNullOrEmpty(a.User.PhoneNumber) && a.User.PhoneNumber.ToLower().Contains(searchLower)));
        }

        if (categoryId.HasValue)
        {
            query = query.Where(a => a.CategoryId == categoryId.Value);
        }

        if (minPrice.HasValue)
        {
            query = query.Where(a => a.Cost >= minPrice.Value);
        }

        if (maxPrice.HasValue)
        {
            query = query.Where(a => a.Cost <= maxPrice.Value);
        }

        if (sortBy?.ToLower() == "cost")
        {
            query = sortOrder?.ToLower() == "asc" 
                ? query.OrderBy(a => a.Cost) 
                : query.OrderByDescending(a => a.Cost);
        }
        else
        {
            query = sortOrder?.ToLower() == "asc"
                ? query.OrderBy(a => a.PublicationDate)
                : query.OrderByDescending(a => a.PublicationDate);
        }

        var ads = await query.ToListAsync();

        var result = ads.Select(a => new AdResponse
        {
            Id = a.Id,
            Title = a.Title,
            Description = a.Description,
            Cost = a.Cost,
            PublicationDate = a.PublicationDate,
            CategoryName = a.Category?.Name ?? "",
            UserName = a.User?.Name ?? "",
            UserPhoneNumber = a.User?.PhoneNumber ?? "",
            UserId = a.UserId,
            Photos = a.Photos.Select(p => new PhotoResponse
            {
                Id = p.Id,
                ImageData = p.ImageData,
                ImageUrl = p.ImageUrl,
                FileName = p.FileName
            }).ToList()
        }).ToList();

        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<AdResponse>> GetAd(int id)
    {
        var ad = await _db.Ads
            .Include(a => a.Category)
            .Include(a => a.User)
            .Include(a => a.Photos)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (ad == null)
        {
            return NotFound();
        }

        return Ok(new AdResponse
        {
            Id = ad.Id,
            Title = ad.Title,
            Description = ad.Description,
            Cost = ad.Cost,
            PublicationDate = ad.PublicationDate,
            CategoryName = ad.Category?.Name ?? "",
            UserName = ad.User?.Name ?? "",
            UserPhoneNumber = ad.User?.PhoneNumber ?? "",
            UserId = ad.UserId,
            Photos = ad.Photos.Select(p => new PhotoResponse
            {
                Id = p.Id,
                ImageData = p.ImageData,
                ImageUrl = p.ImageUrl,
                FileName = p.FileName
            }).ToList()
        });
    }

    [HttpGet("user/{userId}")]
    public async Task<ActionResult<List<AdResponse>>> GetUserAds(int userId)
    {
        var ads = await _db.Ads
            .Include(a => a.Category)
            .Include(a => a.User)
            .Include(a => a.Photos)
            .Where(a => a.UserId == userId)
            .OrderByDescending(a => a.PublicationDate)
            .ToListAsync();

        var result = ads.Select(a => new AdResponse
        {
            Id = a.Id,
            Title = a.Title,
            Description = a.Description,
            Cost = a.Cost,
            PublicationDate = a.PublicationDate,
            CategoryName = a.Category?.Name ?? "",
            UserName = a.User?.Name ?? "",
            UserPhoneNumber = a.User?.PhoneNumber ?? "",
            UserId = a.UserId,
            Photos = a.Photos.Select(p => new PhotoResponse
            {
                Id = p.Id,
                ImageData = p.ImageData,
                ImageUrl = p.ImageUrl,
                FileName = p.FileName
            }).ToList()
        }).ToList();

        return Ok(result);
    }

    [HttpPost]
    public async Task<ActionResult<AdResponse>> CreateAd([FromBody] AdCreateRequest request, [FromQuery] int userId)
    {
        if (request == null)
        {
            return BadRequest(new { message = "Request is required" });
        }

        if (string.IsNullOrWhiteSpace(request.Title))
        {
            return BadRequest(new { message = "Title is required" });
        }

        if (string.IsNullOrWhiteSpace(request.Description))
        {
            return BadRequest(new { message = "Description is required" });
        }

        if (request.Cost < 0)
        {
            return BadRequest(new { message = "Cost cannot be negative" });
        }

        var user = await _db.Users.FindAsync(userId);
        if (user == null || user.Role == UserRole.Guest)
        {
            return Unauthorized(new { message = "Only registered users can create ads" });
        }

        var category = await _db.Categories.FindAsync(request.CategoryId);
        if (category == null)
        {
            return BadRequest(new { message = "Invalid category" });
        }

        var ad = new Ad
        {
            Title = request.Title,
            Description = request.Description,
            Cost = request.Cost,
            PublicationDate = DateTime.UtcNow,
            UserId = userId,
            CategoryId = request.CategoryId
        };

        _db.Ads.Add(ad);
        await _db.SaveChangesAsync();
        
        Console.WriteLine($"Ad created successfully: ID={ad.Id}, Title={ad.Title}, UserId={ad.UserId}");

        if (request.Photos != null && request.Photos.Count > 0)
        {
            var photos = request.Photos
                .Where(p => !string.IsNullOrWhiteSpace(p.ImageData) || !string.IsNullOrWhiteSpace(p.ImageUrl))
                .Select(p => new Photo
                {
                    ImageData = p.ImageData ?? "",
                    ImageUrl = p.ImageUrl ?? "",
                    FileName = p.FileName ?? "",
                    AdId = ad.Id
                }).ToList();

            if (photos.Any())
            {
                _db.Photos.AddRange(photos);
                await _db.SaveChangesAsync();
                Console.WriteLine($"Added {photos.Count} photo(s) to ad ID={ad.Id}");
            }
        }

        return Ok(new AdResponse
        {
            Id = ad.Id,
            Title = ad.Title,
            Description = ad.Description,
            Cost = ad.Cost,
            PublicationDate = ad.PublicationDate,
            CategoryName = category.Name,
            UserName = user.Name,
            UserPhoneNumber = user.PhoneNumber ?? "",
            UserId = ad.UserId,
            Photos = request.Photos?.Select(p => new PhotoResponse
            {
                ImageData = p.ImageData,
                ImageUrl = p.ImageUrl,
                FileName = p.FileName
            }).ToList() ?? new List<PhotoResponse>()
        });
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<AdResponse>> UpdateAd(int id, [FromBody] AdUpdateRequest request, [FromQuery] int userId)
    {
        var ad = await _db.Ads
            .Include(a => a.Photos)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (ad == null)
        {
            return NotFound();
        }

        var user = await _db.Users.FindAsync(userId);
        if (user == null || (user.Role != UserRole.Administrator && ad.UserId != userId))
        {
            return Unauthorized(new { message = "You don't have permission to edit this ad" });
        }

        if (!string.IsNullOrWhiteSpace(request.Title))
        {
            ad.Title = request.Title;
        }

        if (!string.IsNullOrWhiteSpace(request.Description))
        {
            ad.Description = request.Description;
        }

        if (request.Cost.HasValue)
        {
            ad.Cost = request.Cost.Value;
        }

        if (request.CategoryId.HasValue)
        {
            var category = await _db.Categories.FindAsync(request.CategoryId.Value);
            if (category != null)
            {
                ad.CategoryId = request.CategoryId.Value;
            }
        }

        if (request.Photos != null)
        {
            _db.Photos.RemoveRange(ad.Photos);
            
            if (request.Photos.Any())
            {
                var photos = request.Photos
                    .Where(p => !string.IsNullOrWhiteSpace(p.ImageData) || !string.IsNullOrWhiteSpace(p.ImageUrl))
                    .Select(p => new Photo
                {
                    ImageData = p.ImageData ?? "",
                    ImageUrl = p.ImageUrl ?? "",
                    FileName = p.FileName,
                    AdId = ad.Id
                }).ToList();
                _db.Photos.AddRange(photos);
            }
        }

        await _db.SaveChangesAsync();

        var updatedAd = await _db.Ads
            .Include(a => a.Category)
            .Include(a => a.User)
            .Include(a => a.Photos)
            .FirstOrDefaultAsync(a => a.Id == id);

        return Ok(new AdResponse
        {
            Id = updatedAd.Id,
            Title = updatedAd.Title,
            Description = updatedAd.Description,
            Cost = updatedAd.Cost,
            PublicationDate = updatedAd.PublicationDate,
            CategoryName = updatedAd.Category?.Name ?? "",
            UserName = updatedAd.User?.Name ?? "",
            UserPhoneNumber = updatedAd.User?.PhoneNumber ?? "",
            UserId = updatedAd.UserId,
            Photos = updatedAd.Photos.Select(p => new PhotoResponse
            {
                Id = p.Id,
                ImageData = p.ImageData,
                ImageUrl = p.ImageUrl,
                FileName = p.FileName
            }).ToList()
        });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteAd(int id, [FromQuery] int userId)
    {
        var ad = await _db.Ads
            .Include(a => a.Photos)
            .FirstOrDefaultAsync(a => a.Id == id);
        
        if (ad == null)
        {
            return NotFound();
        }

        var user = await _db.Users.FindAsync(userId);
        if (user == null || (user.Role != UserRole.Administrator && ad.UserId != userId))
        {
            return Unauthorized(new { message = "You don't have permission to delete this ad" });
        }

        // Delete all photos for this ad
        _db.Photos.RemoveRange(ad.Photos);
        
        // Delete the ad
        _db.Ads.Remove(ad);
        await _db.SaveChangesAsync();

        return Ok(new { message = "Ad deleted successfully" });
    }
}
