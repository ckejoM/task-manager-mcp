using ModelContextProtocol;
using ModelContextProtocol.Server;
using System.ComponentModel;
using TaskManagerMcp.Server.Data;

namespace TaskManagerMcp.Server.Tools;

[McpServerToolType]
public static class TaskTools
{
    [McpServerTool(Name = "create_task"), Description("Creates a new task and returns it with its assigned id.")]
    public static async Task<TaskItem> CreateTask(
        TaskDbContext context,
        [Description("Short task title, max 200 characters.")] string title,
        [Description("Optional longer details.")] string? description = null,
        [Description("Task priority. Defaults to Medium.")] TaskPriority priority = TaskPriority.Medium,
        [Description("Optional due date in ISO 8601 format, e.g. 2026-12-05T17:00:00+01:00.")] DateTimeOffset? dueAt = null,
        CancellationToken cancellationToken = default) 
    {
        ValidateRequest(title, dueAt);

        var task = new TaskItem
        {
            Title = title,
            Description = description,
            Priority = priority,
            DueAt = dueAt,
            CreatedAt = DateTimeOffset.UtcNow
        };

        context.Add(task);
        await context.SaveChangesAsync(cancellationToken);

        return task;
    }

    private static void ValidateRequest(string title, DateTimeOffset? dueAt)
    {
        if(string.IsNullOrWhiteSpace(title))
        {
            throw new McpException("Title cannot be empty.");
        }

        if(title.Length > TaskConstants.MaxTitleLength)
        {
            throw new McpException($"Title cannot exceed {TaskConstants.MaxTitleLength} characters.");
        }

        if(dueAt < DateTimeOffset.UtcNow)
        {
            throw new McpException("Due date cannot be in the past.");
        }
    }
}
