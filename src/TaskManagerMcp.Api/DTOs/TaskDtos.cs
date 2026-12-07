using System.ComponentModel.DataAnnotations;
using TaskManagerMcp.Api.Data;

namespace TaskManagerMcp.Api.DTOs;

public enum TaskStatusFilter { Open, Completed, All }
public record TaskDto(
    int Id,
    string Title,
    string? Description,
    TaskPriority Priority,
    DateTimeOffset? DueAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset? CompletedAt)
{
    public static TaskDto From(TaskItem t) =>
        new(t.Id, t.Title, t.Description, t.Priority, t.DueAt, t.CreatedAt, t.CompletedAt);
}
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