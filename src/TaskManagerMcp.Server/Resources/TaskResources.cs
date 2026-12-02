using Microsoft.EntityFrameworkCore;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using System.ComponentModel;
using System.Text.Json;
using TaskManagerMcp.Server.Common;
using TaskManagerMcp.Server.Data;

namespace TaskManagerMcp.Server.Resources;

[McpServerResourceType]
public static class TaskResources
{
    [McpServerResource(UriTemplate = "task://{id}", Name = "task", MimeType = "application/json")]
    [Description("A single task by id, as JSON.")]
    public static async Task<TextResourceContents> GetTask(TaskDbContext context, int id, CancellationToken cancellationToken = default)
    {
        var task = await context.Tasks.FindAsync([id], cancellationToken) 
            ?? throw new McpException($"Task {id} was not found");

        return new TextResourceContents
        {
            Uri = $"task://{id}",
            MimeType = "application/json",
            Text = JsonSerializer.Serialize(task, JsonDefaults.Options)
        };
    }

    [McpServerResource(UriTemplate = "tasks://open", Name = "open-tasks", MimeType = "application/json")]
    [Description("All currently open tasks (CompletedAt is null), newest first, as JSON.")]
    public static async Task<TextResourceContents> GetOpenTasks(TaskDbContext context, CancellationToken cancellationToken = default) 
    {
        var tasks = await context.Tasks
            .AsNoTracking()
            .Where(t => t.CompletedAt == null)
            .OrderByDescending(t => t.Id)
            .ToListAsync(cancellationToken);

        return new TextResourceContents()
        {
            Uri = "tasks://open",
            MimeType = "application/json",
            Text = JsonSerializer.Serialize(tasks, JsonDefaults.Options)
        };
    }
}
