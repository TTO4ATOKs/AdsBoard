using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Server.Data;
using Server.Models;

namespace Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CategoriesController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public CategoriesController(ApplicationDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<List<Category>>> GetCategories()
    {
        var categories = await _db.Categories.OrderBy(c => c.Name).ToListAsync();
        return Ok(categories);
    }

    [HttpPost]
    public async Task<ActionResult<Category>> CreateCategory([FromBody] CreateCategoryRequest request, [FromQuery] int? adminId)
    {
        // Check if admin
        if (!adminId.HasValue)
        {
            return Unauthorized(new { message = "Admin ID is required" });
        }

        var admin = await _db.Users.FindAsync(adminId.Value);
        if (admin == null || admin.Role != UserRole.Administrator)
        {
            return Unauthorized(new { message = "Only administrators can create categories" });
        }

        if (request == null || string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest(new { message = "Category name is required" });
        }

        // Check if category already exists
        if (await _db.Categories.AnyAsync(c => c.Name == request.Name.Trim()))
        {
            return BadRequest(new { message = "Category with this name already exists" });
        }

        var category = new Category
        {
            Name = request.Name.Trim(),
            Description = request.Description?.Trim() ?? ""
        };

        _db.Categories.Add(category);
        await _db.SaveChangesAsync();

        return Ok(category);
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<Category>> UpdateCategory(int id, [FromBody] UpdateCategoryRequest request, [FromQuery] int? adminId)
    {
        // Check if admin
        if (!adminId.HasValue)
        {
            return Unauthorized(new { message = "Admin ID is required" });
        }

        var admin = await _db.Users.FindAsync(adminId.Value);
        if (admin == null || admin.Role != UserRole.Administrator)
        {
            return Unauthorized(new { message = "Only administrators can update categories" });
        }

        var category = await _db.Categories.FindAsync(id);
        if (category == null)
        {
            return NotFound();
        }

        if (!string.IsNullOrWhiteSpace(request.Name))
        {
            // Check if name is already taken by another category
            if (await _db.Categories.AnyAsync(c => c.Name == request.Name.Trim() && c.Id != id))
            {
                return BadRequest(new { message = "Category with this name already exists" });
            }
            category.Name = request.Name.Trim();
        }

        if (request.Description != null)
        {
            category.Description = request.Description.Trim();
        }

        await _db.SaveChangesAsync();

        return Ok(category);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteCategory(int id, [FromQuery] int? adminId)
    {
        // Check if admin
        if (!adminId.HasValue)
        {
            return Unauthorized(new { message = "Admin ID is required" });
        }

        var admin = await _db.Users.FindAsync(adminId.Value);
        if (admin == null || admin.Role != UserRole.Administrator)
        {
            return Unauthorized(new { message = "Only administrators can delete categories" });
        }

        var category = await _db.Categories.FindAsync(id);
        if (category == null)
        {
            return NotFound();
        }

        // Delete all ads and photos in this category
        var categoryAds = await _db.Ads
            .Include(a => a.Photos)
            .Where(a => a.CategoryId == id)
            .ToListAsync();

        foreach (var ad in categoryAds)
        {
            // Delete all photos for this ad
            _db.Photos.RemoveRange(ad.Photos);
            // Delete the ad
            _db.Ads.Remove(ad);
        }

        // Delete the category
        _db.Categories.Remove(category);
        await _db.SaveChangesAsync();

        return Ok(new { message = "Category and all associated ads deleted successfully" });
    }
}

public class CreateCategoryRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class UpdateCategoryRequest
{
    public string? Name { get; set; }
    public string? Description { get; set; }
}
