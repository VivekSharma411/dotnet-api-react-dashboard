using Inventory.Api.Data;
using Inventory.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Api.Endpoints;

public record ProductDto(int Id, string Name, string Sku, string Category, decimal Price, int Stock, DateTime UpdatedAt);

public record ProductRequest(string? Name, string? Sku, string? Category, decimal Price, int Stock);

public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int Total);

public static class ProductEndpoints
{
    public const int MaxPageSize = 100;

    public static void MapProductEndpoints(this IEndpointRouteBuilder app)
    {
        // Any signed-in user can read; only admins can change data.
        var group = app.MapGroup("/api/products").RequireAuthorization();

        group.MapGet("/", async (string? search, string? category, int? page, int? pageSize, AppDbContext db, CancellationToken ct) =>
        {
            var size = Math.Clamp(pageSize ?? 20, 1, MaxPageSize);
            var current = Math.Max(page ?? 1, 1);

            var query = db.Products.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(p => p.Name.ToLower().Contains(term) || p.Sku.ToLower().Contains(term));
            }
            if (!string.IsNullOrWhiteSpace(category))
            {
                query = query.Where(p => p.Category == category);
            }

            var total = await query.CountAsync(ct);
            var items = await query
                .OrderBy(p => p.Name)
                .Skip((current - 1) * size)
                .Take(size)
                .Select(p => new ProductDto(p.Id, p.Name, p.Sku, p.Category, p.Price, p.Stock, p.UpdatedAt))
                .ToListAsync(ct);

            return Results.Ok(new PagedResult<ProductDto>(items, current, size, total));
        });

        group.MapGet("/{id:int}", async (int id, AppDbContext db, CancellationToken ct) =>
            await db.Products.AsNoTracking().SingleOrDefaultAsync(p => p.Id == id, ct) is { } p
                ? Results.Ok(ToDto(p))
                : Results.NotFound());

        group.MapPost("/", async (ProductRequest request, AppDbContext db, TimeProvider clock, CancellationToken ct) =>
        {
            var errors = await ValidateAsync(request, db, existingId: null, ct);
            if (errors.Count > 0) return Results.ValidationProblem(errors);

            var now = clock.GetUtcNow().UtcDateTime;
            var product = new Product
            {
                Name = request.Name!.Trim(),
                Sku = NormalizeSku(request.Sku!),
                Category = NormalizeCategory(request.Category),
                Price = request.Price,
                Stock = request.Stock,
                CreatedAt = now,
                UpdatedAt = now,
            };
            db.Products.Add(product);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/products/{product.Id}", ToDto(product));
        })
        .RequireAuthorization(policy => policy.RequireRole(Roles.Admin));

        group.MapPut("/{id:int}", async (int id, ProductRequest request, AppDbContext db, TimeProvider clock, CancellationToken ct) =>
        {
            var product = await db.Products.SingleOrDefaultAsync(p => p.Id == id, ct);
            if (product is null) return Results.NotFound();

            var errors = await ValidateAsync(request, db, existingId: id, ct);
            if (errors.Count > 0) return Results.ValidationProblem(errors);

            product.Name = request.Name!.Trim();
            product.Sku = NormalizeSku(request.Sku!);
            product.Category = NormalizeCategory(request.Category);
            product.Price = request.Price;
            product.Stock = request.Stock;
            product.UpdatedAt = clock.GetUtcNow().UtcDateTime;
            await db.SaveChangesAsync(ct);
            return Results.Ok(ToDto(product));
        })
        .RequireAuthorization(policy => policy.RequireRole(Roles.Admin));

        group.MapDelete("/{id:int}", async (int id, AppDbContext db, CancellationToken ct) =>
        {
            var product = await db.Products.SingleOrDefaultAsync(p => p.Id == id, ct);
            if (product is null) return Results.NotFound();
            db.Products.Remove(product);
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        })
        .RequireAuthorization(policy => policy.RequireRole(Roles.Admin));
    }

    private static ProductDto ToDto(Product p) => new(p.Id, p.Name, p.Sku, p.Category, p.Price, p.Stock, p.UpdatedAt);

    private static string NormalizeSku(string sku) => sku.Trim().ToUpperInvariant();

    private static string NormalizeCategory(string? category) =>
        string.IsNullOrWhiteSpace(category) ? "General" : category.Trim();

    /// <summary>Returns field errors in the shape of a ValidationProblem (field -> messages).</summary>
    public static async Task<Dictionary<string, string[]>> ValidateAsync(
        ProductRequest request, AppDbContext db, int? existingId, CancellationToken ct)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(request.Name)) errors["name"] = ["Name is required."];
        else if (request.Name.Trim().Length > 100) errors["name"] = ["Name must be 100 characters or fewer."];

        if (string.IsNullOrWhiteSpace(request.Sku)) errors["sku"] = ["SKU is required."];
        else if (request.Sku.Trim().Length > 40) errors["sku"] = ["SKU must be 40 characters or fewer."];

        if (request.Category?.Trim().Length > 50) errors["category"] = ["Category must be 50 characters or fewer."];
        if (request.Price < 0) errors["price"] = ["Price can't be negative."];
        if (request.Stock < 0) errors["stock"] = ["Stock can't be negative."];

        if (!errors.ContainsKey("sku"))
        {
            var sku = NormalizeSku(request.Sku!);
            var taken = await db.Products.AnyAsync(p => p.Sku == sku && p.Id != existingId, ct);
            if (taken) errors["sku"] = ["Another product already uses this SKU."];
        }

        return errors;
    }
}
