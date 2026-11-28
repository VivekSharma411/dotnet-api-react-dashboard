using Inventory.Api.Auth;
using Inventory.Api.Data;
using Inventory.Api.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Api.Endpoints;

public record LoginRequest(string? Email, string? Password);

public record LoginResponse(string Token, DateTime ExpiresAt, string Email, string Name, string Role);

public static class AuthEndpoints
{
    private static readonly PasswordHasher<User> Hasher = new();

    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/auth/login", async (LoginRequest request, AppDbContext db, JwtTokenService tokens, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrEmpty(request.Password))
            {
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["credentials"] = ["Email and password are required."],
                });
            }

            var email = request.Email.Trim().ToLowerInvariant();
            var user = await db.Users.SingleOrDefaultAsync(u => u.Email == email, ct);

            // Same response for unknown email and wrong password, so emails can't be probed.
            if (user is null || Hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
            {
                return Results.Problem(title: "Invalid email or password.", statusCode: StatusCodes.Status401Unauthorized);
            }

            var (token, expiresAt) = tokens.CreateToken(user);
            return Results.Ok(new LoginResponse(token, expiresAt, user.Email, user.Name, user.Role));
        })
        .AllowAnonymous()
        .WithName("Login");
    }
}
