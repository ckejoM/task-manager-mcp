# Project plan

A task-manager MCP server in C# (.NET 10, official ModelContextProtocol C# SDK, EF Core + SQLite).
Each milestone ends with a quiz and an annotated tag.

Legend: [x] done, [ ] to do. Commit messages are planned, not final.

## M0 - Hello-world stdio server + Inspector (tag `v0.1.0`) - DONE

- [x] `chore: add .gitignore for .NET`
- [x] `chore: scaffold solution and server console project`
- [x] `docs: add README`
- [x] `build: add packages`
- [x] `feat: host MCP server over stdio with stderr logging`
- [x] `feat: add server_time tool`
- [x] `feat: add ping_pong tool`
- [x] `docs: document tools and how to run Inspector`
- [x] `chore: add MIT license`
- [x] Tag `v0.1.0`, public repo on GitHub

## M1 - Real task tools with EF Core + SQLite (tag `v0.2.0`) - DONE

- [x] `feat: add TaskItem entity and EF Core Sqlite package`
- [x] `feat: add TaskDbContext and register SQLite in DI`
- [x] `feat: add initial migration and apply it on startup`
- [x] `feat: add create_task tool` (with input validation)
- [x] `refactor: reuse title length constant and drop partial from TaskTools`
- [x] `feat: add list_tasks tool with status filter and paging`
- [x] `build: remove accidental EntityFramework 6 package`
- [x] `feat: add update_task tool`
- [x] `feat: add complete_task tool`
- [x] `fix: pass FindAsync key as array`
- [x] `feat: add delete_task tool`
- [x] Exercise every tool in Inspector, including invalid arguments
- [x] `docs: document task tools in README`
- [x] M1 quiz, then tag `v0.2.0`

## M2 - Resources and prompts (tag `v0.3.0`) - DONE

- [x] `feat: add task://{id} resource template`
- [x] `feat: add tasks://open resource`
- [x] `feat: add weekly_review prompt` (tells the model to call list_tasks, not invent tasks)
- [x] Check in Inspector: resources/list, resources/read, prompts/list, prompts/get
- [x] `docs: document resources and prompts`
- [x] M2 quiz, then tag `v0.3.0`

## M3 - Real host: Cursor (tag `v0.4.0`) - DONE

Claude Desktop is not installed. The project plan requires at least one real host (Claude Desktop and/or Cursor); Cursor covers that. It can be added later the same way: `%APPDATA%\Claude\claude_desktop_config.json`, absolute paths, then a full quit and restart.

- [ ] Claude Desktop `mcpServers` entry — skipped for M3, not installed
- [x] Cursor `.cursor/mcp.json` entry (gitignored; example in the README)
- [x] A realistic user task with at least two tool calls in Cursor (`list_tasks`, then `create_task`)
- [x] Debug via host logs if needed (not needed; Cursor worked)
- [x] `docs: add Cursor MCP setup`
- [x] M3 quiz, then tag `v0.4.0`

## M4 - Streamable HTTP + architecture variant B (tag `v0.5.0`) - DONE

Variant A: the MCP server owns the logic and EF Core in one process.
Variant B (current): a separate ASP.NET Core Web API owns the logic and database; the MCP server is a thin adapter calling its endpoints over HTTP. The host (Cursor) still talks to the MCP server over stdio.

Streamable HTTP was skipped by decision. It would change how the host reaches the MCP server (HTTP `url` instead of a child process on stdio), not how the MCP server reaches the API. The concept is covered in the README; for a local host, HTTP would only add deployment concerns (a separate process to start, host binding, AllowedHosts). It can be added later: `ModelContextProtocol.AspNetCore` 2.4.1, `WithHttpTransport()`, `MapMcp("/mcp")`, and `"url"` in the Cursor `mcp.json`.

- [ ] `feat: add Streamable HTTP host` (ModelContextProtocol.AspNetCore, WithHttpTransport, MapMcp) — skipped by decision, server stays on stdio
- [ ] Restrict AllowedHosts, bind to localhost — skipped by decision, server stays on stdio
- [ ] Connect Inspector and Cursor (`url`) to the HTTP endpoint — skipped by decision, server stays on stdio
- [x] `feat: add TaskManager Web API project` (variant B)
- [x] `feat: add MCP adapter that calls the Web API` (variant B)
- [x] `docs: explain variant A vs B and stdio vs HTTP`
- [x] M4 quiz, then tag `v0.5.0`

## M5 - Tests, CI, final README, demo (tag `v1.0.0`)

- [ ] `test: add test project` and tests for tools (in-memory transport or host-free domain tests)
- [ ] `ci: add GitHub Actions build and test workflow`
- [ ] Final README: problem, architecture diagram, demo GIF, how to run (stdio and HTTP), host configs, what I learned, limitations
- [ ] `docs: add demo GIF`
- [ ] M5 quiz, then tag `v1.0.0`
- [ ] LinkedIn write-up
