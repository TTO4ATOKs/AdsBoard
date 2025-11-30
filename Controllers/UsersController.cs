using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Server.Data;
using Server.Models;
using Server.Models.DTOs;

namespace Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public UsersController(ApplicationDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<List<UserResponseWithPassword>>> GetAllUsers([FromQuery] int? adminId)
    {
        // Check if admin
        if (adminId.HasValue)
        {
            var admin = await _db.Users.FindAsync(adminId.Value);
            if (admin == null || admin.Role != UserRole.Administrator)
            {
                return Unauthorized(new { message = "Only administrators can view all users" });
            }
        }
        else
        {
            return Unauthorized(new { message = "Admin ID is required" });
        }

        var users = await _db.Users.OrderBy(u => u.Login).ToListAsync();
        var result = users.Select(u => new UserResponseWithPassword
        {
            Id = u.Id,
            Login = u.Login,
            Password = u.Password, // Include password for admin
            Name = u.Name,
            PhoneNumber = u.PhoneNumber,
            Role = u.Role
        }).ToList();

        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetUser(int id, [FromQuery] int? adminId)
    {
        var user = await _db.Users.FindAsync(id);
        if (user == null)
        {
            return NotFound();
        }

        // Check if admin - if so, return password
        bool isAdmin = false;
        if (adminId.HasValue)
        {
            var admin = await _db.Users.FindAsync(adminId.Value);
            isAdmin = admin != null && admin.Role == UserRole.Administrator;
        }

        if (isAdmin)
        {
            return Ok(new UserResponseWithPassword
            {
                Id = user.Id,
                Login = user.Login,
                Password = user.Password,
                Name = user.Name,
                PhoneNumber = user.PhoneNumber,
                Role = user.Role
            });
        }
        else
        {
            return Ok(new UserResponse
            {
                Id = user.Id,
                Login = user.Login,
                Name = user.Name,
                PhoneNumber = user.PhoneNumber,
                Role = user.Role
            });
        }
    }

    [HttpPost]
    public async Task<ActionResult<UserResponse>> CreateUser([FromBody] CreateUserRequest request, [FromQuery] int? adminId)
    {
        // Check if admin
        if (adminId.HasValue)
        {
            var admin = await _db.Users.FindAsync(adminId.Value);
            if (admin == null || admin.Role != UserRole.Administrator)
            {
                return Unauthorized(new { message = "Only administrators can create users" });
            }
        }
        else
        {
            return Unauthorized(new { message = "Admin ID is required" });
        }

        if (request == null)
        {
            return BadRequest(new { message = "Request is required" });
        }

        if (string.IsNullOrWhiteSpace(request.Login))
        {
            return BadRequest(new { message = "Login is required" });
        }

        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 3)
        {
            return BadRequest(new { message = "Password must be at least 3 characters" });
        }

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest(new { message = "Name is required" });
        }

        if (await _db.Users.AnyAsync(u => u.Login == request.Login))
        {
            return BadRequest(new { message = "Login already exists" });
        }

        var user = new User
        {
            Login = request.Login.Trim(),
            Password = request.Password,
            Name = request.Name.Trim(),
            PhoneNumber = request.PhoneNumber?.Trim() ?? "",
            Role = request.Role ?? UserRole.User,
            CreatedAt = DateTime.UtcNow
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        return Ok(new UserResponse
        {
            Id = user.Id,
            Login = user.Login,
            Name = user.Name,
            PhoneNumber = user.PhoneNumber,
            Role = user.Role
        });
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<UserResponse>> UpdateUser(int id, [FromBody] UpdateUserRequest request, [FromQuery] int? userId)
    {
        var user = await _db.Users.FindAsync(id);
        if (user == null)
        {
            return NotFound();
        }

        // Check if admin or user updating their own profile
        bool isAdmin = false;
        if (userId.HasValue)
        {
            var currentUser = await _db.Users.FindAsync(userId.Value);
            isAdmin = currentUser != null && currentUser.Role == UserRole.Administrator;
            
            // Regular user can only update their own profile
            if (!isAdmin && id != userId.Value)
            {
                return Unauthorized(new { message = "You can only update your own profile" });
            }
        }
        else
        {
            // If no userId provided, allow update (for backward compatibility with existing client code)
            // But restrict to name and phone only
        }

        if (!string.IsNullOrWhiteSpace(request.Name))
        {
            user.Name = request.Name.Trim();
        }

        if (request.PhoneNumber != null)
        {
            user.PhoneNumber = request.PhoneNumber.Trim();
        }

        // Admin can update login, password, and role
        if (isAdmin)
        {
            if (!string.IsNullOrWhiteSpace(request.Login))
            {
                // Check if login is already taken by another user
                if (await _db.Users.AnyAsync(u => u.Login == request.Login && u.Id != id))
                {
                    return BadRequest(new { message = "Login already exists" });
                }
                user.Login = request.Login.Trim();
            }

            if (!string.IsNullOrWhiteSpace(request.Password))
            {
                if (request.Password.Length < 3)
                {
                    return BadRequest(new { message = "Password must be at least 3 characters" });
                }
                user.Password = request.Password;
            }

            if (request.Role.HasValue)
            {
                user.Role = request.Role.Value;
            }
        }

        await _db.SaveChangesAsync();

        return Ok(new UserResponse
        {
            Id = user.Id,
            Login = user.Login,
            Name = user.Name,
            PhoneNumber = user.PhoneNumber,
            Role = user.Role
        });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteUser(int id, [FromQuery] int? adminId)
    {
        // Check if admin
        if (!adminId.HasValue)
        {
            return Unauthorized(new { message = "Admin ID is required" });
        }

        var admin = await _db.Users.FindAsync(adminId.Value);
        if (admin == null || admin.Role != UserRole.Administrator)
        {
            return Unauthorized(new { message = "Only administrators can delete users" });
        }

        var user = await _db.Users.FindAsync(id);
        if (user == null)
        {
            return NotFound();
        }

        // Prevent deleting yourself
        if (user.Id == adminId.Value)
        {
            return BadRequest(new { message = "You cannot delete your own account" });
        }

        // Delete all ads and photos for this user
        var userAds = await _db.Ads
            .Include(a => a.Photos)
            .Where(a => a.UserId == id)
            .ToListAsync();

        foreach (var ad in userAds)
        {
            // Delete all photos for this ad
            _db.Photos.RemoveRange(ad.Photos);
            // Delete the ad
            _db.Ads.Remove(ad);
        }

        // Delete the user
        _db.Users.Remove(user);
        await _db.SaveChangesAsync();

        return Ok(new { message = "User and all associated ads deleted successfully" });
    }
}

public class UpdateUserRequest
{
    public string? Name { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Login { get; set; }
    public string? Password { get; set; }
    public UserRole? Role { get; set; }
}

public class CreateUserRequest
{
    public string Login { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public UserRole? Role { get; set; }
}
