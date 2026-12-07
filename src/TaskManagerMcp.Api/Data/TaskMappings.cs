using TaskManagerMcp.Contracts;

namespace TaskManagerMcp.Api.Data;

public static class TaskMappings
{
    public static TaskDto ToDto(this TaskItem t) =>
        new(t.Id, t.Title, t.Description, t.Priority, t.DueAt, t.CreatedAt, t.CompletedAt);
}