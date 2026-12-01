# Task Manager MCP Server

A task-manager [Model Context Protocol](https://modelcontextprotocol.io) (MCP) server written in C# with the official [MCP C# SDK](https://github.com/modelcontextprotocol/csharp-sdk), .NET 10, and SQLite via EF Core.

It lets AI hosts such as Claude Desktop and Cursor create, list, update, complete, and delete tasks through MCP tools.

## Status

**M1: real task tools.** Five task tools backed by SQLite through EF Core, tested in MCP Inspector. See [docs/PLAN.md](docs/PLAN.md) for the milestone plan and progress.

## Tech stack

- .NET 10 (LTS)
- `ModelContextProtocol` 2.4.0 (official C# SDK)
- `Microsoft.Extensions.Hosting` 10.0.15 (Generic Host, dependency injection, logging)
- `Microsoft.EntityFrameworkCore.Sqlite` 10.0.15 with code-first migrations

## Tools

### Task tools

| Tool | Arguments | Returns | Notes |
| --- | --- | --- | --- |
| `create_task` | `title` (required, max 200 chars), `description`, `priority` (`Low` / `Medium` / `High`, default `Medium`), `dueAt` (ISO 8601) | The created task with its `id` | Rejects an empty or too long title and a due date in the past |
| `list_tasks` | `status` (`Open` / `Completed` / `All`, default `Open`), `limit` (1 to 50, default 20), `offset` (default 0) | `items`, `total`, `offset`, `limit` | Read-only. Newest first. `total` tells the model whether more pages exist |
| `update_task` | `id` (required), then any of `title`, `description`, `priority`, `dueAt` | The updated task | Only the fields you pass change. Idempotent |
| `complete_task` | `id` (required) | The completed task | Sets `completedAt`. Calling it again on a completed task returns it unchanged. Idempotent |
| `delete_task` | `id` (required) | A confirmation message | Destructive and permanent. Deleting a missing id is not an error. Idempotent |

A task is open while `completedAt` is null, so status is derived from one field instead of being stored twice.

Errors the model can fix, such as an unknown id or an invalid title, are returned as tool errors (`isError: true`) with a message that says what to do next, for example "Task 7 not found. Use list_tasks to see valid ids."

### Utility tools

| Tool | Arguments | Returns |
| --- | --- | --- |
| `server_time` | none | Current server time in UTC (ISO 8601) |
| `ping_pong` | `message` (string) | The message with a `Pong :` prefix, to check the server is reachable |

## Data storage

Tasks are stored in a SQLite database at:

- Windows: `%LOCALAPPDATA%\TaskManagerMcp\tasks.db`
- Linux: `~/.local/share/TaskManagerMcp/tasks.db`
- macOS: `~/Library/Application Support/TaskManagerMcp/tasks.db`

The path is absolute on purpose. MCP hosts start stdio servers from a working directory they choose, so a relative path would put the database in an unpredictable place.

EF Core migrations are applied automatically on startup, so the database is created on the first run. The database file is not part of the repository.

## Run with MCP Inspector

Requires the .NET 10 SDK and Node.js 22.23.4+, 24.22.1+, or 26.12.1+.

From the repo root:

```powershell
npx @modelcontextprotocol/inspector dotnet run --project src/TaskManagerMcp.Server
```

In the Inspector UI, click **Connect**, open **Tools**, click **List Tools**, pick a tool, and click **Run Tool**. The **History** panel shows the JSON-RPC `tools/list` and `tools/call` messages.

A quick check of the task tools: create two tasks, list them, complete one, list with `status: All`, then delete one.

## Development

Add a migration after changing the model (requires `dotnet-ef` 10.0.15):

```powershell
dotnet ef migrations add <Name> --project src/TaskManagerMcp.Server --output-dir Data/Migrations
```

## License

[MIT](LICENSE.txt)
