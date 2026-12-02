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
}
