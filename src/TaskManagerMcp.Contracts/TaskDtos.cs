using System.ComponentModel.DataAnnotations;

namespace TaskManagerMcp.Contracts;

public static class TaskConstants
{
    public const int MaxTitleLength = 200;
}

public enum TaskPriority
{
    Low,
    Medium,
    High
}

public enum TaskStatusFilter { Open, Completed, All }

public record TaskDto(
    int Id,
    string Title,
    string? Description,
    TaskPriority Priority,
    DateTimeOffset? DueAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset? CompletedAt);

public record TaskListResult(IReadOnlyList<TaskDto> Items, int Total, int Offset, int Limit);

public record CreateTaskRequest(
    [Required, MaxLength(TaskConstants.MaxTitleLength)] string Title,
    string? Description,
    TaskPriority Priority = TaskPriority.Medium,
    DateTimeOffset? DueAt = null);

public record UpdateTaskRequest(
    [MaxLength(TaskConstants.MaxTitleLength)] string? Title,
    string? Description,
    TaskPriority? Priority,
    DateTimeOffset? DueAt);