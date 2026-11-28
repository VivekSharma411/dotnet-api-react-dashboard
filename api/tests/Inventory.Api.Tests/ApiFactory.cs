using System.Net.Http.Headers;
using System.Net.Http.Json;
using Inventory.Api.Endpoints;
using Microsoft.AspNetCore.Mvc.Testing;

// Tests set process-wide environment variables, so run them one at a time.
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace Inventory.Api.Tests;

/// <summary>Starts the real API in memory with its own empty in-memory database.</summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public ApiFactory()
    {
        // Program reads these while building, so they must be set before the host starts.
        Environment.SetEnvironmentVariable("Database__Provider", "InMemory");
        Environment.SetEnvironmentVariable("Database__InMemoryName", $"tests-{Guid.NewGuid()}");
    }

    public async Task<HttpClient> CreateClientAsAsync(string email, string password)
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password));
        response.EnsureSuccessStatusCode();
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.Token);
        return client;
    }

    public Task<HttpClient> CreateAdminClientAsync() => CreateClientAsAsync("admin@example.com", "Admin123!");

    public Task<HttpClient> CreateViewerClientAsync() => CreateClientAsAsync("viewer@example.com", "Viewer123!");
}
