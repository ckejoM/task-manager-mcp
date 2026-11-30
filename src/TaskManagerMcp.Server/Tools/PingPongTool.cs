using ModelContextProtocol.Server;
using System.ComponentModel;

namespace TaskManagerMcp.Server.Tools;

[McpServerToolType]
public static class PingPongTool
{
    [McpServerTool(Name = "ping_pong"), Description("Echoes the message back with a 'Pong:' prefix. Use to check that the MCP server is reachable.")]
    public static string Pong([Description("Text to echo back after 'Pong:'.")] string message) => $"Pong : {message}";
}
