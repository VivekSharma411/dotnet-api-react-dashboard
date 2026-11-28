using Inventory.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Api.Endpoints;

public record CategorySummary(string Category, int Products, int Units);

public record DashboardSummary(
    int TotalProducts,
    int TotalUnits,
    decimal InventoryValue,
    int LowStock,
    int OutOfStock,
    IReadOnlyList<CategorySummary> Categories);

public static class DashboardEndpoints
{
    /// <summary>Products with fewer units than this (but more than zero) count as low stock.</summary>
    public const int LowStockThreshold = 10;

    public static void MapDashboardEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/dashboard/summary", async (AppDbContext db, CancellationToken ct) =>
        {
            var products = db.Products.AsNoTracking();

            // Sort before mapping to the record: EF can translate ordering on an anonymous type, not on a record's constructor arguments.
            var categories = (await products
                    .GroupBy(p => p.Category)
                    .Select(g => new { Category = g.Key, Products = g.Count(), Units = g.Sum(p => p.Stock) })
                    .OrderByDescending(c => c.Units)
                    .ThenBy(c => c.Category)
                    .ToListAsync(ct))
                .Select(c => new CategorySummary(c.Category, c.Products, c.Units))
                .ToList();

            var summary = new DashboardSummary(
                TotalProducts: await products.CountAsync(ct),
                TotalUnits: await products.SumAsync(p => p.Stock, ct),
                InventoryValue: await products.SumAsync(p => p.Price * p.Stock, ct),
                LowStock: await products.CountAsync(p => p.Stock > 0 && p.Stock < LowStockThreshold, ct),
                OutOfStock: await products.CountAsync(p => p.Stock == 0, ct),
                Categories: categories);

            return Results.Ok(summary);
        })
        .RequireAuthorization();
    }
}
