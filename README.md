# Task Manager MCP Server

[![CI](https://github.com/ckejoM/task-manager-mcp/actions/workflows/ci.yml/badge.svg)](https://github.com/ckejoM/task-manager-mcp/actions/workflows/ci.yml)

A task-manager [Model Context Protocol](https://modelcontextprotocol.io) (MCP) server written in C# with the official [MCP C# SDK](https://github.com/modelcontextprotocol/csharp-sdk) and .NET 10. The MCP server is a thin adapter that calls a separate ASP.NET Core Web API, and that API owns the SQLite database through EF Core (architecture variant B).

It lets AI hosts such as Claude Desktop and Cursor create, list, update, complete, and delete tasks through MCP tools. It also exposes tasks as MCP resources and ships a `weekly_review` prompt.

## Demo

Recorded in MCP Inspector over stdio: connecting the server, creating two tasks, listing open tasks, completing one, and the error returned for a task id that does not exist.

![Demo in MCP Inspector: connect over stdio, create two tasks, list them, complete one, and see the not-found error](docs/demo.gif)

## Status

**v1.0.0.** Five task tools, two resources, and a prompt, tested in MCP Inspector and used from Cursor over stdio. The MCP server is a thin adapter over an ASP.NET Core Task API that owns the SQLite database. Unit tests cover tool validation, `TaskApiClient` status mapping, and not-found handling, and run on every push in GitHub Actions. Streamable HTTP between the host and the MCP server was skipped by decision (see [Architecture](#architecture)). See [docs/PLAN.md](docs/PLAN.md) for the milestone plan.

## Tech stack

- .NET 10 (LTS)
- `ModelContextProtocol` 2.4.1 (official C# SDK, stdio transport)
- `Microsoft.Extensions.Hosting` 10.0.15 (Generic Host, dependency injection, logging)
- `Microsoft.Extensions.Http` 10.0.15 (typed `HttpClient` for the Task API)
- ASP.NET Core Web API with controllers (`TaskManagerMcp.Api`)
- `Microsoft.EntityFrameworkCore.Sqlite` 10.0.15 with code-first migrations (API only)

### Projects

| Project | Role |
| --- | --- |
| `src/TaskManagerMcp.Server` | MCP server on stdio. Tools, resources, and the prompt. Calls the Task API through `TaskApiClient`. No EF Core, no database access |
| `src/TaskManagerMcp.Api` | ASP.NET Core Web API. REST endpoints under `/api/tasks`, EF Core, SQLite, migrations |
| `src/TaskManagerMcp.Contracts` | Shared DTOs and enums (`TaskDto`, `CreateTaskRequest`, `TaskPriority`, ...). Referenced by both; references nothing itself |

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
| `tasks://open` | Direct. Fixed URI, shown in the resource list | Up to 50 most recent open tasks (`completedAt` is null), newest first, as JSON |

Both use the same JSON options (`JsonDefaults.Options`), so `priority` is written as a string (`"High"`), not a number.

## Prompts

A prompt is a reusable message template. The user picks it in the host, the server returns the message, and the host inserts it into the conversation as a user message. A prompt does not query the database itself.

| Prompt | Arguments | What it does |
| --- | --- | --- |
| `weekly_review` | none | Asks the model to call `list_tasks` for open and completed tasks, never invent tasks or ids, summarize what got done, what is overdue or due soon, and the top 3 next focus items, and not change any task unless asked |

## Architecture

### Variant A vs variant B

- **Variant A** (how this project started): the MCP server owns the tools, the business rules, EF Core, and the database in one process.
- **Variant B** (current): a separate ASP.NET Core Web API owns the business rules, EF Core, and the database, and exposes REST endpoints. The MCP server becomes a thin adapter: its tools and resources translate MCP calls into HTTP calls to the API through a typed `HttpClient` (`TaskApiClient`).

Why B: there is one owner of the data and the rules. Migrations, validation, and behavior such as the idempotent `complete` live in one place, and any other client (a web UI, a script) can use the same API. The cost is a second process: the API must be running for the MCP server to work.

```mermaid
flowchart LR
    Cursor["Cursor"] -- "stdio (JSON-RPC)" --> MCP["MCP server<br/>thin adapter"]
    MCP -- "HTTP" --> API["Task API<br/>ASP.NET Core"]
    API -- "EF Core" --> DB[("SQLite")]
```

The shared `TaskManagerMcp.Contracts` project holds the request and response DTOs, so the MCP server and the API agree on the JSON shape without the MCP server referencing the API project.

### stdio vs Streamable HTTP

These are two different links, and it is easy to mix them up:

| | stdio (this repo) | Streamable HTTP |
| --- | --- | --- |
| Who starts the MCP server | The host (Cursor) starts it as a child process | You start it yourself, as a web application |
| How the host reaches it | JSON-RPC over stdin/stdout | HTTP requests to an endpoint such as `/mcp` |
| Cursor `mcp.json` | `"command"` + `"args"` | `"url"` |
| Needed packages | `ModelContextProtocol` | `ModelContextProtocol.AspNetCore` |

This repo uses **stdio** between Cursor and the MCP server. Streamable HTTP was skipped by decision: it changes only how the host reaches the MCP server, not how the MCP server reaches the API, and for a local host it adds deployment concerns (a process to start and keep running, host binding, `AllowedHosts`) without a benefit here. To add it later: reference `ModelContextProtocol.AspNetCore`, call `WithHttpTransport()` and `MapMcp("/mcp")`, and point Cursor at the endpoint with `"url": "http://localhost:5003/mcp"`.

## Data storage

Tasks are stored in a SQLite database at:

- Windows: `%LOCALAPPDATA%\TaskManagerMcp\tasks.db`
- Linux: `~/.local/share/TaskManagerMcp/tasks.db`
- macOS: `~/Library/Application Support/TaskManagerMcp/tasks.db`

Only the Task API opens this file. The path is absolute on purpose, so the database is always in the same place regardless of the working directory the process starts from.

The API applies EF Core migrations automatically on startup, so the database is created on the first run. The database file is not part of the repository.

## Run the Task API

From the repo root:

```powershell
dotnet run --project src/TaskManagerMcp.Api --launch-profile http
```

The API listens on `http://localhost:5002` and applies pending migrations on startup. `src/TaskManagerMcp.Api/TaskManagerMcp.Api.http` has example REST requests for every endpoint.

The MCP server reads the API address from configuration key `TaskApi:BaseUrl` and defaults to `http://localhost:5002/`. To point it at another address, set the environment variable `TaskApi__BaseUrl`.

## Run with MCP Inspector

Requires the .NET 10 SDK and Node.js 22.23.4+, 24.22.1+, or 26.12.1+.

Start the Task API first and leave it running (see [Run the Task API](#run-the-task-api)). Then, from the repo root:

```powershell
npx @modelcontextprotocol/inspector dotnet run --project src/TaskManagerMcp.Server
```

In the Inspector UI, click **Connect**, open **Tools**, click **List Tools**, pick a tool, and click **Run Tool**. The **History** panel shows the JSON-RPC `tools/list` and `tools/call` messages.

A quick check of the resources and the prompt: open **Resources**, click **List Resources**, and read `tasks://open`. Under **Resource Templates**, read `task://{id}` with an existing id and a missing one. Open **Prompts**, click **List Prompts**, then **Get Prompt** for `weekly_review`.

A quick check of the task tools: create two tasks, list them, complete one, list with `status: All`, then delete one.

## Use with Cursor

Cursor starts this server as a child process and talks to it over stdio. JSON-RPC goes on stdout. Logs go to stderr.

1. Open the **repository root** as the Cursor workspace (File, Open Folder). Cursor reads `.cursor/mcp.json` from that folder, not from a parent folder.
2. Start the Task API (see [Run the Task API](#run-the-task-api)). Cursor does not start it, and every task tool and resource fails if it is not running.
3. Build once, because the config below uses `--no-build`:

```powershell
dotnet build src/TaskManagerMcp.Server
```

4. Create `.cursor/mcp.json`. This file is gitignored on purpose: it holds absolute paths that only work on your machine. Use this shape and replace the project path with yours:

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

5. Reload MCP servers in Cursor. Then ask for something that needs more than one tool, for example: "List my open tasks, then create a task titled Cursor MCP check with high priority."

After you change code, run `dotnet build` again and reload MCP. With `--no-build`, Cursor keeps running the last successful build.

If the project file is not picked up, the same JSON can go in the user-level `%USERPROFILE%\.cursor\mcp.json`. Prefer the project file so the config stays next to this repo.

If the API runs at a different address, add an `env` block to the server entry:

```json
"env": {
  "TaskApi__BaseUrl": "http://localhost:5002/"
}
```

## Tests

Unit tests live in `tests/TaskManagerMcp.Server.Tests` (xUnit v3). They run without the Task API: a `FakeHttpHandler` returns the HTTP status and JSON the test needs, so each test checks one translation step, for example that a 404 becomes `null` in `TaskApiClient`, or that `update_task` turns that `null` into an `McpException`.

```powershell
dotnet test
```

GitHub Actions runs the build and the tests on every push to `main` and on every pull request (see [`.github/workflows/ci.yml`](.github/workflows/ci.yml)).

## What I learned

- **MCP primitives.** Tools are actions the model decides to call, resources are read-only data attached by URI, and prompts are templates the user picks. Each one fits a different job.
- **stdio is strict about stdout.** JSON-RPC goes over stdout, so anything else written there (logs, MSBuild output) breaks the protocol. Logs go to stderr, and the Cursor config uses `--no-build`.
- **Tool descriptions are part of the API.** The model picks a tool and fills its arguments from the name, description, and parameter descriptions, so they say what the tool does and when to use it.
- **Errors should help the model recover.** An unknown id or an invalid title comes back as a tool error (`isError: true`) with a message that says what to do next, such as "Use list_tasks to see valid ids."
- **One owner of the data.** Moving from variant A to variant B put EF Core, migrations, and business rules in the Task API. The MCP server became a thin adapter, at the cost of a second process that must be running.
- **HTTP details matter.** `BaseAddress` must end with `/` and relative paths must not start with `/`, otherwise part of the path is dropped.
- **Translate at the boundary.** `TaskApiClient` turns HTTP statuses into C# values (404 becomes `null` or `false`), and the tool turns those values into what the model sees.
- **Test the translations, not everything.** A fake `HttpMessageHandler` lets unit tests check status mapping, JSON parsing, and validation without a running API or database.

## Limitations

- stdio only. Streamable HTTP was skipped by decision; see [stdio vs Streamable HTTP](#stdio-vs-streamable-http) for how to add it.
- The Task API must be started separately before the MCP server can serve task tools and resources.
- Single local user: no authentication, and all tasks live in one SQLite file.
- `tasks://open` returns at most 50 tasks.
- Resources serialize JSON in PascalCase, while tools use camelCase.
- Tested with MCP Inspector and Cursor. Claude Desktop is not set up.
- Unit tests cover the MCP server and its API client. The Task API has no integration tests yet.

## Development

Add a migration after changing the model (requires `dotnet-ef` 10.0.15). Migrations belong to the API, the only project that uses EF Core:

```powershell
dotnet ef migrations add <Name> --project src/TaskManagerMcp.Api --output-dir Data/Migrations
```

## License

[MIT](LICENSE.txt)
