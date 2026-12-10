using System.Net;
using System.Net.Http.Json;
using DevBoard.Api.Features.Tasks;
using Shouldly;

namespace DevBoard.Api.Tests;

public sealed class TaskTests(DevBoardApiFactory factory) : IClassFixture<DevBoardApiFactory>
{
    [Fact]
    public async Task Create_ListAndUpdateStatus_WorksForTheOwner()
    {
        using var anonymous = factory.CreateClient();
        var auth = await anonymous.RegisterAsync(ApiTestExtensions.UniqueEmail("tasks"));
        using var client = factory.CreateAuthenticatedClient(auth.AccessToken);

        var createResponse = await client.PostAsJsonAsync("/api/tasks", new
        {
            title = "Escribir tests",
            description = "Cubrir el flujo principal",
            priority = "High",
            dueDate = "2026-12-31",
        });

        createResponse.StatusCode.ShouldBe(HttpStatusCode.Created);
        var created = await createResponse.Content.ReadFromJsonAsync<TaskDto>();
        created.ShouldNotBeNull();
        created.Status.ShouldBe(Data.TaskItemStatus.Todo);

        var page = await client.GetFromJsonAsync<TaskPage>("/api/tasks?status=Todo&priority=High");
        page.ShouldNotBeNull();
        page.Total.ShouldBe(1);
        page.Items.Single().Id.ShouldBe(created.Id);

        var statusResponse = await client.PatchAsJsonAsync(
            $"/api/tasks/{created.Id}/status",
            new { status = "Done" });

        statusResponse.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var updated = await client.GetFromJsonAsync<TaskDto>($"/api/tasks/{created.Id}");
        updated.ShouldNotBeNull();
        updated.Status.ShouldBe(Data.TaskItemStatus.Done);
        updated.CompletedAtUtc.ShouldNotBeNull();
    }

    [Fact]
    public async Task Tasks_AreIsolatedBetweenUsers()
    {
        using var anonymous = factory.CreateClient();

        var owner = await anonymous.RegisterAsync(ApiTestExtensions.UniqueEmail("owner"));
        using var ownerClient = factory.CreateAuthenticatedClient(owner.AccessToken);

        var created = await ownerClient.PostAsJsonAsync("/api/tasks", new
        {
            title = "Tarea privada",
            priority = "Medium",
        });
        var task = await created.Content.ReadFromJsonAsync<TaskDto>();
        task.ShouldNotBeNull();

        var stranger = await anonymous.RegisterAsync(ApiTestExtensions.UniqueEmail("stranger"));
        using var strangerClient = factory.CreateAuthenticatedClient(stranger.AccessToken);

        var getResponse = await strangerClient.GetAsync($"/api/tasks/{task.Id}");
        getResponse.StatusCode.ShouldBe(HttpStatusCode.NotFound);

        var deleteResponse = await strangerClient.DeleteAsync($"/api/tasks/{task.Id}");
        deleteResponse.StatusCode.ShouldBe(HttpStatusCode.NotFound);

        var page = await strangerClient.GetFromJsonAsync<TaskPage>("/api/tasks");
        page.ShouldNotBeNull();
        page.Total.ShouldBe(0);
    }

    [Fact]
    public async Task Create_WithoutTitle_ReturnsValidationProblem()
    {
        using var anonymous = factory.CreateClient();
        var auth = await anonymous.RegisterAsync(ApiTestExtensions.UniqueEmail("validation"));
        using var client = factory.CreateAuthenticatedClient(auth.AccessToken);

        var response = await client.PostAsJsonAsync("/api/tasks", new
        {
            title = "   ",
            priority = "Low",
        });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Delete_RemovesTheTask()
    {
        using var anonymous = factory.CreateClient();
        var auth = await anonymous.RegisterAsync(ApiTestExtensions.UniqueEmail("delete"));
        using var client = factory.CreateAuthenticatedClient(auth.AccessToken);

        var created = await client.PostAsJsonAsync("/api/tasks", new { title = "Temporal" });
        var task = await created.Content.ReadFromJsonAsync<TaskDto>();
        task.ShouldNotBeNull();

        var deleteResponse = await client.DeleteAsync($"/api/tasks/{task.Id}");
        deleteResponse.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var getResponse = await client.GetAsync($"/api/tasks/{task.Id}");
        getResponse.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
