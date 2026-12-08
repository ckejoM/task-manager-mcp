using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using System.ComponentModel;
using System.Text.Json;
using TaskManagerMcp.Contracts;
using TaskManagerMcp.Server.Api;
using TaskManagerMcp.Server.Common;

namespace TaskManagerMcp.Server.Resources;

[McpServerResourceType]
public static class TaskResources
{
    [McpServerResource(UriTemplate = "task://{id}", Name = "task", MimeType = "application/json")]
    [Description("A single task by id, as JSON.")]
    public static async Task<TextResourceContents> GetTask(TaskApiClient client, int id, CancellationToken cancellationToken = default)
    {
        var task = await client.GetAsync(id, cancellationToken)
            ?? throw new McpException($"Task {id} was not found");

        return new TextResourceContents
        {
            Uri = $"task://{id}",
            MimeType = "application/json",
            Text = JsonSerializer.Serialize(task, JsonDefaults.Options)
        };
    }

    [McpServerResource(UriTemplate = "tasks://open", Name = "open-tasks", MimeType = "application/json")]
    [Description("Up to 50 most recent open tasks (CompletedAt is null), newest first, as JSON.")]
    public static async Task<TextResourceContents> GetOpenTasks(TaskApiClient client, CancellationToken cancellationToken = default) 
    {
        var tasks = await client.ListAsync(TaskStatusFilter.Open, 50, 0, cancellationToken);

        return new TextResourceContents()
        {
            Uri = "tasks://open",
            MimeType = "application/json",
            Text = JsonSerializer.Serialize(tasks.Items, JsonDefaults.Options)
        };
    }
}
