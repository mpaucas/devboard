using System.Net;
using System.Net.Http.Json;
using DevBoard.Api.Features.Auth;
using Shouldly;

namespace DevBoard.Api.Tests;

public sealed class AuthTests(DevBoardApiFactory factory) : IClassFixture<DevBoardApiFactory>
{
    [Fact]
    public async Task Register_ReturnsTokens_AndMeReturnsTheUser()
    {
        using var client = factory.CreateClient();
        var email = ApiTestExtensions.UniqueEmail("register");

        var auth = await client.RegisterAsync(email, "Michael Paucas");

        auth.AccessToken.ShouldNotBeNullOrWhiteSpace();
        auth.RefreshToken.ShouldNotBeNullOrWhiteSpace();
        auth.User.Email.ShouldBe(email);
        auth.User.DisplayName.ShouldBe("Michael Paucas");

        using var authenticated = factory.CreateAuthenticatedClient(auth.AccessToken);
        var me = await authenticated.GetFromJsonAsync<UserDto>("/api/auth/me");

        me.ShouldNotBeNull();
        me.Id.ShouldBe(auth.User.Id);
    }

    [Fact]
    public async Task Register_WithDuplicateEmail_ReturnsConflict()
    {
        using var client = factory.CreateClient();
        var email = ApiTestExtensions.UniqueEmail("duplicate");

        await client.RegisterAsync(email);

        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            email,
            displayName = "Duplicate",
            password = ApiTestExtensions.DefaultPassword,
        });

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Login_WithWrongPassword_ReturnsUnauthorized()
    {
        using var client = factory.CreateClient();
        var email = ApiTestExtensions.UniqueEmail("login");

        await client.RegisterAsync(email);

        var response = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email,
            password = "WrongPassword123",
        });

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Refresh_RotatesToken_AndRejectsTheOldOne()
    {
        using var client = factory.CreateClient();
        var email = ApiTestExtensions.UniqueEmail("refresh");

        var auth = await client.RegisterAsync(email);

        var refreshedResponse = await client.PostAsJsonAsync("/api/auth/refresh", new
        {
            refreshToken = auth.RefreshToken,
        });

        refreshedResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        var refreshed = await refreshedResponse.Content.ReadFromJsonAsync<AuthResponse>();
        refreshed.ShouldNotBeNull();
        refreshed.RefreshToken.ShouldNotBe(auth.RefreshToken);

        var replay = await client.PostAsJsonAsync("/api/auth/refresh", new
        {
            refreshToken = auth.RefreshToken,
        });

        replay.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task TasksEndpoint_WithoutToken_ReturnsUnauthorized()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/tasks");

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }
}
