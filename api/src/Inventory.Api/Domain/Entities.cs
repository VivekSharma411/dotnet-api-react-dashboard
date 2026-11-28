namespace Inventory.Api.Domain;

public class Product
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string Sku { get; set; }
    public string Category { get; set; } = "General";
    public decimal Price { get; set; }
    public int Stock { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class User
{
    public int Id { get; set; }
    public required string Email { get; set; }
    public required string Name { get; set; }
    public string PasswordHash { get; set; } = "";
    public required string Role { get; set; }
}

public static class Roles
{
    /// <summary>Can read and change everything.</summary>
    public const string Admin = "admin";

    /// <summary>Read-only access.</summary>
    public const string Viewer = "viewer";
}
