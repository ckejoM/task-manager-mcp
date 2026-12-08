using ModelContextProtocol;
using ModelContextProtocol.Server;
using System.ComponentModel;
using TaskManagerMcp.Contracts;
using TaskManagerMcp.Server.Api;

namespace TaskManagerMcp.Server.Tools;

[McpServerToolType]
public static class TaskTools
{
    [McpServerTool(Name = "create_task"), Description("Creates a new task and returns it with its assigned id.")]
    public static async Task<TaskDto> CreateTask(
        TaskApiClient api,
        [Description("Short task title, max 200 characters.")] string title,
        [Description("Optional longer details.")] string? description = null,
        [Description("Task priority. Defaults to Medium.")] TaskPriority priority = TaskPriority.Medium,
        [Description("Optional due date in ISO 8601 format, e.g. 2026-12-05T17:00:00+01:00.")] DateTimeOffset? dueAt = null,
        CancellationToken cancellationToken = default) 
    {
        ValidateRequest(title, dueAt);

        var request = new CreateTaskRequest(title, description, priority, dueAt);

        return await api.CreateAsync(request, cancellationToken);
    }

    [McpServerTool(Name = "list_tasks", ReadOnly = true)]
    [Description("Lists tasks, newest first. Use offset and limit to page through results; 'total' tells how many tasks match the filter.")]
    public static async Task<TaskListResult> ListTasks(
        TaskApiClient api,
        [Description("Which tasks to return. Defaults to Open.")] TaskStatusFilter status = TaskStatusFilter.Open,
        [Description("Max number of tasks to return, 1 to 50. Defaults to 20.")] int limit = 20,
        [Description("Number of tasks to skip, for paging. Defaults to 0.")] int offset = 0,
        CancellationToken cancellationToken = default)
    {
        return await api.ListAsync(status, limit, offset, cancellationToken);
    }

    [McpServerTool(Name = "update_task", Idempotent = true)]
    [Description("Updates fields of an existing task. Only the fields you pass are changed; omitted fields keep their current value. Returns the updated task.")]
    public static async Task<TaskDto> UpdateTask(
        TaskApiClient api,
        [Description("Id of the task to update.")] int id,
        [Description("New title, max 200 characters.")] string? title = null,
        [Description("New description.")] string? description = null,
        [Description("New priority.")] TaskPriority? priority = null,
        [Description("New due date in ISO 8601 format.")] DateTimeOffset? dueAt = null,
        CancellationToken cancellationToken = default)
    {
        if (title is not null) ValidateRequest(title, dueAt);
        else if (dueAt < DateTimeOffset.UtcNow) throw new McpException("Due date cannot be in the past.");

        var request = new UpdateTaskRequest(title, description, priority, dueAt);

        return await api.UpdateAsync(id, request, cancellationToken)
            ?? throw new McpException($"Task {id} not found. Use list_tasks to see valid ids.");
    }

    [McpServerTool(Name = "complete_task", Idempotent = true)]
    [Description("Marks a task as done. Safe to call again on an already completed task; it is returned unchanged.")]
    public static async Task<TaskDto> CompleteTask(
        TaskApiClient api,
        [Description("Id of the task to complete.")] int id,
        CancellationToken cancellationToken = default)
    {
        return await api.CompleteAsync(id, cancellationToken)
            ?? throw new McpException($"Task {id} not found. Use list_tasks to see valid ids.");
    }

    [McpServerTool(Name = "delete_task", Destructive = true, Idempotent = true)]
    [Description("Permanently deletes a task. This cannot be undone. Prefer complete_task when the user just finished the task; delete only when they explicitly ask to remove it.")]
    public static async Task<string> DeleteTask(
        TaskApiClient api,
        [Description("Id of the task to delete.")] int id,
        CancellationToken cancellationToken = default)
    {
        var deleted = await api.DeleteAsync(id, cancellationToken);

        return deleted
            ? $"Task {id} deleted."
            : $"Task {id} did not exist. Nothing was deleted.";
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
