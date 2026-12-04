# Task Manager MCP Server

A task-manager [Model Context Protocol](https://modelcontextprotocol.io) (MCP) server written in C# with the official [MCP C# SDK](https://github.com/modelcontextprotocol/csharp-sdk), .NET 10, and SQLite via EF Core.

It lets AI hosts such as Claude Desktop and Cursor create, list, update, complete, and delete tasks through MCP tools. It also exposes tasks as MCP resources and ships a `weekly_review` prompt.

## Status

**M3: real host.** Five task tools backed by SQLite through EF Core, plus resources and a prompt, tested in MCP Inspector and used from Cursor over stdio. Claude Desktop is not set up yet. See [docs/PLAN.md](docs/PLAN.md) for the milestone plan and progress.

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

## Resources

Resources are read-only data that a user or host attaches to the conversation by URI. Unlike tools, the model does not decide to call them. The data is already in context, so the model does not need a round trip such as `list_tasks` to know which task is meant.

| URI | Kind | Returns |
| --- | --- | --- |
| `task://{id}` | Template. `{id}` is filled in when the resource is read | One task as JSON |
| `tasks://open` | Direct. Fixed URI, shown in the resource list | All open tasks (`completedAt` is null), newest first, as JSON |

Both use the same JSON options (`JsonDefaults.Options`), so `priority` is written as a string (`"High"`), not a number.

## Prompts

A prompt is a reusable message template. The user picks it in the host, the server returns the message, and the host inserts it into the conversation as a user message. A prompt does not query the database itself.

| Prompt | Arguments | What it does |
| --- | --- | --- |
| `weekly_review` | none | Asks the model to call `list_tasks` for open and completed tasks, never invent tasks or ids, summarize what got done, what is overdue or due soon, and the top 3 next focus items, and not change any task unless asked |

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

A quick check of the resources and the prompt: open **Resources**, click **List Resources**, and read `tasks://open`. Under **Resource Templates**, read `task://{id}` with an existing id and a missing one. Open **Prompts**, click **List Prompts**, then **Get Prompt** for `weekly_review`.

A quick check of the task tools: create two tasks, list them, complete one, list with `status: All`, then delete one.

## Use with Cursor

Cursor starts this server as a child process and talks to it over stdio. JSON-RPC goes on stdout. Logs go to stderr.

1. Open the **repository root** as the Cursor workspace (File, Open Folder). Cursor reads `.cursor/mcp.json` from that folder, not from a parent folder.
2. Build once, because the config below uses `--no-build`:

```powershell
dotnet build src/TaskManagerMcp.Server
```

3. Create `.cursor/mcp.json`. This file is gitignored on purpose: it holds absolute paths that only work on your machine. Use this shape and replace the project path with yours:

```json
{
  "mcpServers": {
    "task-manager": {
      "type": "stdio",
      "command": "C:\\Program Files\\dotnet\\dotnet.exe",
      "args": [
        "run",
        "--project",
        "C:\\absolute\\path\\to\\task-manager-mcp\\src\\TaskManagerMcp.Server",
        "--no-build"
      ]
    }
  }
}
```

`"type": "stdio"` is required by Cursor. Both `command` and `--project` must be absolute. `--no-build` stops MSBuild from writing to stdout, which would corrupt the JSON-RPC stream.

4. Reload MCP servers in Cursor. Then ask for something that needs more than one tool, for example: "List my open tasks, then create a task titled Cursor MCP check with high priority."

After you change code, run `dotnet build` again and reload MCP. With `--no-build`, Cursor keeps running the last successful build.

If the project file is not picked up, the same JSON can go in the user-level `%USERPROFILE%\.cursor\mcp.json`. Prefer the project file so the config stays next to this repo.

## Development

Add a migration after changing the model (requires `dotnet-ef` 10.0.15):

```powershell
dotnet ef migrations add <Name> --project src/TaskManagerMcp.Server --output-dir Data/Migrations
```

## License

[MIT](LICENSE.txt)
