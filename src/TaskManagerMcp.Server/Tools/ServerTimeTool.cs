using ModelContextProtocol.Server;
using System.ComponentModel;

namespace TaskManagerMcp.Server.Tools
{
    [McpServerToolType]
    public static class ServerTimeTool
    {
        [McpServerTool(Name = "server_time"), Description("Returns the current server time in UTC (ISO 8601).")]
        public static string GetServerTime() => DateTimeOffset.UtcNow.ToString("O");
    }
}
