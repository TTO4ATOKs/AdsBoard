using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Server.Data;
using Server.Models;
using Server.Models.DTOs;

namespace Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public AuthController(ApplicationDbContext db)
    {
        _db = db;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.Login) || string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new { message = "Login and password are required" });
        }

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Login == request.Login);
        
        if (user == null)
        {
            Console.WriteLine($"Login attempt failed: User '{request.Login}' not found");
            return Unauthorized(new { message = "No user found with this login" });
        }

        if (user.Password != request.Password)
        {
            Console.WriteLine($"Login attempt failed: Invalid password for user '{request.Login}'");
            return Unauthorized(new { message = "Invalid password" });
        }
        
        Console.WriteLine($"User '{request.Login}' logged in successfully (ID={user.Id}, Role={user.Role})");

        return Ok(new UserResponse
        {
            Id = user.Id,
            Login = user.Login,
            Name = user.Name,
            PhoneNumber = user.PhoneNumber,
            Role = user.Role
        });
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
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
            Role = UserRole.User,
            CreatedAt = DateTime.UtcNow
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        
        Console.WriteLine($"User registered successfully: ID={user.Id}, Login={user.Login}, Name={user.Name}");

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
