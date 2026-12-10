using DevBoard.Api.Data;

namespace DevBoard.Api.Features.Tasks;

public sealed record CreateTaskRequest(
    string? Title,
    string? Description,
    TaskItemStatus? Status,
    TaskPriority? Priority,
    DateOnly? DueDate);

public sealed record UpdateTaskRequest(
    string? Title,
    string? Description,
    TaskPriority? Priority,
    DateOnly? DueDate);

public sealed record UpdateTaskStatusRequest(TaskItemStatus? Status);

public sealed record TaskDto(
    Guid Id,
    string Title,
    string? Description,
    TaskItemStatus Status,
    TaskPriority Priority,
    DateOnly? DueDate,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    DateTime? CompletedAtUtc);

public sealed record TaskPage(
    IReadOnlyList<TaskDto> Items,
    int Total,
    int Page,
    int PageSize);

