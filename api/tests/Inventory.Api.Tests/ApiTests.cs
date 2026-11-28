using System.Net;
using System.Net.Http.Json;
using Inventory.Api.Endpoints;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api.Tests;

public class AuthTests
{
    [Fact]
    public async Task Login_with_valid_credentials_returns_a_token_and_role()
    {
        using var factory = new ApiFactory();
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("ADMIN@example.com ", "Admin123!"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.False(string.IsNullOrEmpty(body!.Token));
        Assert.Equal("admin", body.Role);
    }

    [Theory]
    [InlineData("admin@example.com", "wrong-password")]
    [InlineData("nobody@example.com", "Admin123!")]
    public async Task Login_fails_the_same_way_for_wrong_password_and_unknown_email(string email, string password)
    {
        using var factory = new ApiFactory();

        var response = await factory.CreateClient().PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("Invalid email or password.", problem!.Title);
    }

    [Fact]
    public async Task Protected_endpoints_require_a_token()
    {
        using var factory = new ApiFactory();

        var response = await factory.CreateClient().GetAsync("/api/products");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}

public class ProductTests
{
    [Fact]
    public async Task List_is_paged_sorted_and_searchable()
    {
        using var factory = new ApiFactory();
        var client = await factory.CreateViewerClientAsync();

        var page = await client.GetFromJsonAsync<PagedResult<ProductDto>>("/api/products?pageSize=3&page=2");
        var search = await client.GetFromJsonAsync<PagedResult<ProductDto>>("/api/products?search=MONITOR");

        Assert.Equal(10, page!.Total);
        Assert.Equal(3, page.Items.Count);
        Assert.Equal(page.Items.OrderBy(p => p.Name, StringComparer.Ordinal).Select(p => p.Name), page.Items.Select(p => p.Name));
        Assert.Equal(2, search!.Total);
        Assert.All(search.Items, p => Assert.Contains("Monitor", p.Name));
    }

    [Fact]
    public async Task Admin_can_create_update_and_delete_a_product()
    {
        using var factory = new ApiFactory();
        var client = await factory.CreateAdminClientAsync();

        var created = await client.PostAsJsonAsync("/api/products", new ProductRequest("Desk Lamp", " off-003 ", "Office", 29.5m, 15));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var product = await created.Content.ReadFromJsonAsync<ProductDto>();
        Assert.Equal("OFF-003", product!.Sku);

        var updated = await client.PutAsJsonAsync($"/api/products/{product.Id}", new ProductRequest("Desk Lamp LED", "OFF-003", "Office", 31m, 12));
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        Assert.Equal("Desk Lamp LED", (await updated.Content.ReadFromJsonAsync<ProductDto>())!.Name);

        var deleted = await client.DeleteAsync($"/api/products/{product.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/products/{product.Id}")).StatusCode);
    }

    [Fact]
    public async Task Invalid_input_returns_field_errors()
    {
        using var factory = new ApiFactory();
        var client = await factory.CreateAdminClientAsync();

        var response = await client.PostAsJsonAsync("/api/products", new ProductRequest("", "ACC-001", null, -1m, -5));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains("name", problem!.Errors.Keys);
        Assert.Contains("price", problem.Errors.Keys);
        Assert.Contains("stock", problem.Errors.Keys);
        Assert.Equal("Another product already uses this SKU.", problem.Errors["sku"].Single());
    }

    [Fact]
    public async Task Viewer_can_read_but_not_change_data()
    {
        using var factory = new ApiFactory();
        var client = await factory.CreateViewerClientAsync();

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/products/1")).StatusCode);
        var create = await client.PostAsJsonAsync("/api/products", new ProductRequest("X", "X-1", null, 1m, 1));
        var delete = await client.DeleteAsync("/api/products/1");

        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, delete.StatusCode);
    }
}

public class DashboardTests
{
    [Fact]
    public async Task Summary_reports_totals_and_stock_alerts()
    {
        using var factory = new ApiFactory();
        var client = await factory.CreateViewerClientAsync();

        var summary = await client.GetFromJsonAsync<DashboardSummary>("/api/dashboard/summary");

        // Seed data: 10 products, stock 140+35+8+12+0+22+5+64+9+41 = 336 units.
        Assert.Equal(10, summary!.TotalProducts);
        Assert.Equal(336, summary.TotalUnits);
        Assert.Equal(1, summary.OutOfStock);
        Assert.Equal(3, summary.LowStock); // 8, 5 and 9 units
        Assert.Equal(summary.TotalUnits, summary.Categories.Sum(c => c.Units));
        Assert.True(summary.InventoryValue > 0);
    }
}
