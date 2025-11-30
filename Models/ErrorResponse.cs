namespace Client.Models;

public class ErrorResponse
{
    public string? Message { get; set; }
    public string? message { get; set; } // Support both camelCase and PascalCase
}

