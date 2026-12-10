using System.Net.Http.Headers;
using System.Net.Http.Json;
using DevBoard.Api.Features.Auth;

namespace DevBoard.Api.Tests;

internal static class ApiTestExtensions
{
    public const string DefaultPassword = "Password123";

    public static async Task<AuthResponse> RegisterAsync(
        this HttpClient client,
        string email,
        string displayName = "Test User",
        string password = DefaultPassword)
    {
        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            email,
            displayName,
            password,
        });

        response.EnsureSuccessStatusCode();

        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>();
        return auth ?? throw new InvalidOperationException("The register response did not contain tokens.");
    }

    public static HttpClient CreateAuthenticatedClient(
        this DevBoardApiFactory factory,
        string accessToken)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return client;
    }

    public static string UniqueEmail(string prefix) => $"{prefix}-{Guid.NewGuid():N}@devboard.test";
}
