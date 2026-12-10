using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using DevBoard.Api.Data;
using DevBoard.Api.Services;
using Microsoft.AspNetCore.Identity;

namespace DevBoard.Api.Features.Auth;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Auth");

        group.MapPost("/register", RegisterAsync)
            .WithName("Register")
            .RequireRateLimiting("auth")
            .Produces<AuthResponse>()
            .ProducesValidationProblem();

        group.MapPost("/login", LoginAsync)
            .WithName("Login")
            .RequireRateLimiting("auth")
            .Produces<AuthResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapPost("/refresh", RefreshAsync)
            .WithName("RefreshToken")
            .RequireRateLimiting("auth")
            .Produces<AuthResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapPost("/logout", LogoutAsync)
            .WithName("Logout")
            .RequireAuthorization()
            .Produces(StatusCodes.Status204NoContent);

        group.MapGet("/me", MeAsync)
            .WithName("Me")
            .RequireAuthorization()
            .Produces<UserDto>();

        return app;
    }

    private static async Task<IResult> RegisterAsync(
        RegisterRequest request,
        UserManager<AppUser> users,
        TokenService tokens,
        CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(request.Email) ||
            !new EmailAddressAttribute().IsValid(request.Email.Trim()))
        {
            errors["email"] = ["A valid email address is required."];
        }

        if (string.IsNullOrWhiteSpace(request.DisplayName) ||
            request.DisplayName.Trim().Length is < 2 or > 120)
        {
            errors["displayName"] = ["Display name must be between 2 and 120 characters."];
        }

        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8)
        {
            errors["password"] = ["Password must be at least 8 characters long."];
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var email = request.Email!.Trim();

        if (await users.FindByEmailAsync(email) is not null)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Email already registered");
        }

        var user = new AppUser
        {
            Email = email,
            UserName = email,
            DisplayName = request.DisplayName!.Trim(),
        };

        var result = await users.CreateAsync(user, request.Password!);
        if (!result.Succeeded)
        {
            return Results.ValidationProblem(result.Errors
                .GroupBy(error => error.Code)
                .ToDictionary(
                    group => group.Key,
                    group => group.Select(error => error.Description).ToArray()));
        }

        var response = await tokens.IssueAsync(user, cancellationToken);
        return Results.Created("/api/auth/me", response);
    }

    private static async Task<IResult> LoginAsync(
        LoginRequest request,
        UserManager<AppUser> users,
        TokenService tokens,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["credentials"] = ["Email and password are required."],
            });
        }

        var user = await users.FindByEmailAsync(request.Email.Trim());

        if (user is null)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Invalid credentials");
        }

        if (await users.IsLockedOutAsync(user))
        {
            return Results.Problem(
                statusCode: StatusCodes.Status423Locked,
                title: "Account locked",
                detail: "Too many failed attempts. Try again in a few minutes.");
        }

        if (!await users.CheckPasswordAsync(user, request.Password))
        {
            await users.AccessFailedAsync(user);
            return Results.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Invalid credentials");
        }

        await users.ResetAccessFailedCountAsync(user);

        var response = await tokens.IssueAsync(user, cancellationToken);
        return Results.Ok(response);
    }

    private static async Task<IResult> RefreshAsync(
        RefreshRequest request,
        TokenService tokens,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["refreshToken"] = ["A refresh token is required."],
            });
        }

        var rotated = await tokens.RotateAsync(request.RefreshToken, cancellationToken);

        return rotated is null
            ? Results.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Invalid refresh token",
                detail: "The refresh token is expired, revoked or unknown.")
            : Results.Ok(rotated);
    }

    private static async Task<IResult> LogoutAsync(
        LogoutRequest request,
        TokenService tokens,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            await tokens.RevokeAsync(request.RefreshToken, cancellationToken);
        }

        return Results.NoContent();
    }

    private static async Task<IResult> MeAsync(
        ClaimsPrincipal principal,
        UserManager<AppUser> users)
    {
        var user = await users.FindByIdAsync(principal.GetUserId().ToString());

        return user is null
            ? Results.NotFound()
            : Results.Ok(new UserDto(user.Id, user.Email ?? string.Empty, user.DisplayName));
    }
}
