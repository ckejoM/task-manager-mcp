# Task Manager MCP Server

A task-manager [Model Context Protocol](https://modelcontextprotocol.io) (MCP) server written in C# with the official [MCP C# SDK](https://github.com/modelcontextprotocol/csharp-sdk), .NET 10, and SQLite via EF Core.

It lets AI hosts such as Claude Desktop and Cursor create, list, update, and complete tasks through MCP tools.

## Status

**M0: hello-world stdio server.** There is no database yet. The goal of this milestone is a minimal MCP server over stdio that can be tested in MCP Inspector.

## Tech stack

- .NET 10 (LTS)
- `ModelContextProtocol` 2.4.0 (official C# SDK)
- SQLite + EF Core (from M1)

## Tools

| Tool | Arguments | Returns |
| --- | --- | --- |
| `server_time` | none | Current server time in UTC (ISO 8601) |
| `ping_pong` | `message` (string) | The message with a `Pong :` prefix, to check the server is reachable |

## Run with MCP Inspector

Requires the .NET 10 SDK and Node.js 22.23.4+, 24.22.1+, or 26.12.1+.

From the repo root:

```powershell
npx @modelcontextprotocol/inspector dotnet run --project src/TaskManagerMcp.Server
```

In the Inspector UI, click **Connect**, open **Tools**, click **List Tools**, pick a tool, and click **Run Tool**. The **History** panel shows the JSON-RPC `tools/list` and `tools/call` messages.
