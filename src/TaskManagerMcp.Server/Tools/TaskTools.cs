using Microsoft.EntityFrameworkCore;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using System.ComponentModel;
using TaskManagerMcp.Server.Data;
using TaskManagerMcp.Server.DTOs;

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

    [McpServerTool(Name = "list_tasks", ReadOnly = true)]
    [Description("Lists tasks, newest first. Use offset and limit to page through results; 'total' tells how many tasks match the filter.")]
    public static async Task<TaskListResult> ListTasks(
        TaskDbContext context,
        [Description("Which tasks to return. Defaults to Open.")] TaskStatusFilter status = TaskStatusFilter.Open,
        [Description("Max number of tasks to return, 1 to 50. Defaults to 20.")] int limit = 20,
        [Description("Number of tasks to skip, for paging. Defaults to 0.")] int offset = 0,
        CancellationToken cancellationToken = default)
    {
        limit = Math.Clamp(limit, 1, 50);
        offset = Math.Max(offset, 0);

        var query = context.Tasks.AsNoTracking();

        query = status switch
        {
            TaskStatusFilter.Open => query.Where(t => t.CompletedAt == null),
            TaskStatusFilter.Completed => query.Where(t => t.CompletedAt != null),
            _ => query
        };

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(t => t.Id)
            .Skip(offset)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return new TaskListResult(items, total, offset, limit);
    }

    [McpServerTool(Name = "update_task", Idempotent = true)]
    [Description("Updates fields of an existing task. Only the fields you pass are changed; omitted fields keep their current value. Returns the updated task.")]
    public static async Task<TaskItem> UpdateTask(
        TaskDbContext context,
        [Description("Id of the task to update.")] int id,
        [Description("New title, max 200 characters.")] string? title = null,
        [Description("New description.")] string? description = null,
        [Description("New priority.")] TaskPriority? priority = null,
        [Description("New due date in ISO 8601 format.")] DateTimeOffset? dueAt = null,
        CancellationToken cancellationToken = default)
    {
        var task = await context.Tasks.FindAsync([id], cancellationToken)
            ?? throw new McpException($"Task {id} not found. Use list_tasks to see valid ids.");

        if (title is not null)
        {
            ValidateRequest(title, dueAt);
            task.Title = title;
        }

        if (description is not null) task.Description = description;
        if (priority is not null) task.Priority = priority.Value;
        if (dueAt is not null) task.DueAt = dueAt;

        await context.SaveChangesAsync(cancellationToken);
        return task;
    }

    [McpServerTool(Name = "complete_task", Idempotent = true)]
    [Description("Marks a task as done. Safe to call again on an already completed task; it is returned unchanged.")]
    public static async Task<TaskItem> CompleteTask(
        TaskDbContext context,
        [Description("Id of the task to complete.")] int id,
        CancellationToken cancellationToken = default)
    {
        var task = await context.Tasks.FindAsync([id], cancellationToken)
            ?? throw new McpException($"Task {id} not found. Use list_tasks to see valid ids.");

        if(task.CompletedAt is null)
        {
            task.CompletedAt = DateTimeOffset.UtcNow;
            await context.SaveChangesAsync(cancellationToken);
        }

        return task;
    }

    [McpServerTool(Name = "delete_task", Destructive = true, Idempotent = true)]
    [Description("Permanently deletes a task. This cannot be undone. Prefer complete_task when the user just finished the task; delete only when they explicitly ask to remove it.")]
    public static async Task<string> DeleteTask(
        TaskDbContext context,
        [Description("Id of the task to delete.")] int id,
        CancellationToken cancellationToken = default)
    {
        var deleted = await context.Tasks
            .Where(t => t.Id == id)
            .ExecuteDeleteAsync(cancellationToken);

        return deleted == 0
            ? $"Task {id} did not exist. Nothing was deleted."
            : $"Task {id} deleted.";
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
