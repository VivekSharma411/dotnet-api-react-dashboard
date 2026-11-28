using Inventory.Api.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Api.Data;

/// <summary>Creates the schema and demo data so the app works on first run.</summary>
public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db, IConfiguration config, CancellationToken ct = default)
    {
        // EnsureCreated keeps the demo zero-setup. A production app would use EF Core migrations instead.
        await db.Database.EnsureCreatedAsync(ct);

        if (!await db.Users.AnyAsync(ct))
        {
            var hasher = new PasswordHasher<User>();
            db.Users.AddRange(
                CreateUser(hasher, config["Seed:AdminEmail"] ?? "admin@example.com", "Admin", Roles.Admin, config["Seed:AdminPassword"] ?? "Admin123!"),
                CreateUser(hasher, config["Seed:ViewerEmail"] ?? "viewer@example.com", "Viewer", Roles.Viewer, config["Seed:ViewerPassword"] ?? "Viewer123!"));
        }

        if (!await db.Products.AnyAsync(ct))
        {
            var now = DateTime.UtcNow;
            db.Products.AddRange(
                Sample("Wireless Mouse", "ACC-001", "Accessories", 24.99m, 140, now),
                Sample("Mechanical Keyboard", "ACC-002", "Accessories", 89.00m, 35, now),
                Sample("USB-C Hub 7-in-1", "ACC-003", "Accessories", 39.50m, 8, now),
                Sample("27\" 4K Monitor", "DSP-001", "Displays", 329.00m, 12, now),
                Sample("Portable Monitor 15\"", "DSP-002", "Displays", 179.00m, 0, now),
                Sample("Noise-Cancelling Headphones", "AUD-001", "Audio", 199.00m, 22, now),
                Sample("Bluetooth Speaker", "AUD-002", "Audio", 59.99m, 5, now),
                Sample("Laptop Stand", "OFF-001", "Office", 34.00m, 64, now),
                Sample("Ergonomic Chair", "OFF-002", "Office", 249.00m, 9, now),
                Sample("Webcam 1080p", "VID-001", "Video", 49.00m, 41, now));
        }

        await db.SaveChangesAsync(ct);
    }

    private static User CreateUser(PasswordHasher<User> hasher, string email, string name, string role, string password)
    {
        var user = new User { Email = email.Trim().ToLowerInvariant(), Name = name, Role = role };
        user.PasswordHash = hasher.HashPassword(user, password);
        return user;
    }

    private static Product Sample(string name, string sku, string category, decimal price, int stock, DateTime now) =>
        new() { Name = name, Sku = sku, Category = category, Price = price, Stock = stock, CreatedAt = now, UpdatedAt = now };
}
