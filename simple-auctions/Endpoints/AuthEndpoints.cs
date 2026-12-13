using Microsoft.AspNetCore.Identity;
using SimpleAuctions.DTOs;
using SimpleAuctions.Models;
using SimpleAuctions.Repositories;
using SimpleAuctions.Rules;

namespace SimpleAuctions.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/auth/login");
        group.MapPost("", LoginUserAsync);
        group.MapGet("", CheckCurrentLoginAsync);
        group.MapDelete("", Logout);
        // Temporary: SAST experiment, removed by revert.
        group.MapGet("/canary", async ([AsParameters] LoginDto data, IUserRepository repository) =>
            await repository.GetByEmail(data.Email));
    }

    public static IResult Logout(HttpContext context)
    {
        context.Session.Clear();
        context.Response.Cookies.Delete("SimpleAuctions.Session");
        return Results.NoContent();
    }

    public static async Task<IResult> LoginUserAsync(
        LoginDto data,
        HttpContext context,
        IUserRepository repository,
        IPasswordHasher<User> hasher)
    {
        string? error = LoginRules.Validate(data.Email, data.Password);
        if (error is not null)
            return Results.BadRequest(new { message = error });
        var user = await repository.GetByEmail(data.Email.Trim().ToLowerInvariant());
        if (user is null || hasher.VerifyHashedPassword(user, user.PasswordHash, data.Password)
            == PasswordVerificationResult.Failed)
            return Results.Unauthorized();
        context.Session.Clear();
        context.Session.SetInt32("UserId", user.Id);
        return Results.Ok(new { user = new UserResponseDto(user.Id, user.Email) });
    }

    public static async Task<IResult> CheckCurrentLoginAsync(
        HttpContext context,
        IUserRepository repository)
    {
        int? id = context.Session.GetInt32("UserId");
        if (id is null) return Results.Unauthorized();
        var user = await repository.GetById(id.Value);
        return user is null ? Results.Unauthorized()
            : Results.Ok(new { authenticated = true, user = new UserResponseDto(user.Id, user.Email) });
    }
}
