using System.Security.Claims;
using DevBoard.Api.Data;
using DevBoard.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace DevBoard.Api.Features.Tasks;

public static class TaskEndpoints
{
    private const int MaxTitleLength = 200;
    private const int MaxDescriptionLength = 2000;

    public static IEndpointRouteBuilder MapTaskEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/tasks")
            .WithTags("Tasks")
            .RequireAuthorization();

        group.MapGet("/", ListAsync)
            .WithName("ListTasks")
            .Produces<TaskPage>();

        group.MapGet("/{id:guid}", GetByIdAsync)
            .WithName("GetTask")
            .Produces<TaskDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", CreateAsync)
            .WithName("CreateTask")
            .Produces<TaskDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem();

        group.MapPut("/{id:guid}", UpdateAsync)
            .WithName("UpdateTask")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPatch("/{id:guid}/status", UpdateStatusAsync)
            .WithName("UpdateTaskStatus")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/{id:guid}", DeleteAsync)
            .WithName("DeleteTask")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static async Task<IResult> ListAsync(
        AppDbContext db,
        ClaimsPrincipal principal,
        TaskItemStatus? status,
        TaskPriority? priority,
        string? q,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var userId = principal.GetUserId();
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = db.Tasks.AsNoTracking().Where(task => task.UserId == userId);

        if (status is not null)
        {
            query = query.Where(task => task.Status == status);
        }

        if (priority is not null)
        {
            query = query.Where(task => task.Priority == priority);
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim().ToLowerInvariant();
            query = query.Where(task =>
                task.Title.ToLower().Contains(term) ||
                (task.Description != null && task.Description.ToLower().Contains(term)));
        }

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(task => task.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return Results.Ok(new TaskPage(
            items.Select(ToDto).ToList(),
            total,
            page,
            pageSize));
    }

    private static async Task<IResult> GetByIdAsync(
        Guid id,
        AppDbContext db,
        ClaimsPrincipal principal,
        CancellationToken cancellationToken)
    {
        var userId = principal.GetUserId();

        var task = await db.Tasks
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == id && item.UserId == userId, cancellationToken);

        return task is null ? Results.NotFound() : Results.Ok(ToDto(task));
    }

    private static async Task<IResult> CreateAsync(
        CreateTaskRequest request,
        AppDbContext db,
        ClaimsPrincipal principal,
        CancellationToken cancellationToken)
    {
        var errors = ValidateTitle(request.Title, out var title);
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        if (request.Description?.Length > MaxDescriptionLength)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["description"] = [$"Description cannot exceed {MaxDescriptionLength} characters."],
            });
        }

        var now = DateTime.UtcNow;
        var status = request.Status ?? TaskItemStatus.Todo;

        var task = new TaskItem
        {
            UserId = principal.GetUserId(),
            Title = title,
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            Status = status,
            Priority = request.Priority ?? TaskPriority.Medium,
            DueDate = request.DueDate,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
            CompletedAtUtc = status == TaskItemStatus.Done ? now : null,
        };

        db.Tasks.Add(task);
        await db.SaveChangesAsync(cancellationToken);

        return Results.Created($"/api/tasks/{task.Id}", ToDto(task));
    }

    private static async Task<IResult> UpdateAsync(
        Guid id,
        UpdateTaskRequest request,
        AppDbContext db,
        ClaimsPrincipal principal,
        CancellationToken cancellationToken)
    {
        var errors = ValidateTitle(request.Title, out var title);
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        if (request.Description?.Length > MaxDescriptionLength)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["description"] = [$"Description cannot exceed {MaxDescriptionLength} characters."],
            });
        }

        var userId = principal.GetUserId();

        var task = await db.Tasks
            .SingleOrDefaultAsync(item => item.Id == id && item.UserId == userId, cancellationToken);

        if (task is null)
        {
            return Results.NotFound();
        }

        task.Title = title;
        task.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        task.Priority = request.Priority ?? task.Priority;
        task.DueDate = request.DueDate;
        task.UpdatedAtUtc = DateTime.UtcNow;

        await db.SaveChangesAsync(cancellationToken);

        return Results.NoContent();
    }

    private static async Task<IResult> UpdateStatusAsync(
        Guid id,
        UpdateTaskStatusRequest request,
        AppDbContext db,
        ClaimsPrincipal principal,
        CancellationToken cancellationToken)
    {
        if (request.Status is null || !Enum.IsDefined(request.Status.Value))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["status"] = ["Status must be one of: Todo, InProgress, Done."],
            });
        }

        var userId = principal.GetUserId();

        var task = await db.Tasks
            .SingleOrDefaultAsync(item => item.Id == id && item.UserId == userId, cancellationToken);

        if (task is null)
        {
            return Results.NotFound();
        }

        task.Status = request.Status.Value;
        task.UpdatedAtUtc = DateTime.UtcNow;
        task.CompletedAtUtc = task.Status == TaskItemStatus.Done
            ? task.CompletedAtUtc ?? DateTime.UtcNow
            : null;

        await db.SaveChangesAsync(cancellationToken);

        return Results.NoContent();
    }

    private static async Task<IResult> DeleteAsync(
        Guid id,
        AppDbContext db,
        ClaimsPrincipal principal,
        CancellationToken cancellationToken)
    {
        var userId = principal.GetUserId();

        var task = await db.Tasks
            .SingleOrDefaultAsync(item => item.Id == id && item.UserId == userId, cancellationToken);

        if (task is null)
        {
            return Results.NotFound();
        }

        db.Tasks.Remove(task);
        await db.SaveChangesAsync(cancellationToken);

        return Results.NoContent();
    }

    private static Dictionary<string, string[]> ValidateTitle(string? value, out string title)
    {
        title = value?.Trim() ?? string.Empty;

        var errors = new Dictionary<string, string[]>();

        if (title.Length is < 1 or > MaxTitleLength)
        {
            errors["title"] = [$"Title is required and cannot exceed {MaxTitleLength} characters."];
        }

        return errors;
    }

    private static TaskDto ToDto(TaskItem task) => new(
        task.Id,
        task.Title,
        task.Description,
        task.Status,
        task.Priority,
        task.DueDate,
        task.CreatedAtUtc,
        task.UpdatedAtUtc,
        task.CompletedAtUtc);
}

