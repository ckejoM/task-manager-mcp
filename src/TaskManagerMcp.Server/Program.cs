using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TaskManagerMcp.Server.Api;
using TaskManagerMcp.Server.Data;

var builder = Host.CreateApplicationBuilder(args);

builder.Logging.AddConsole(opt =>
{
    // stdout is the MCP JSON-RPC pipe. All logs must go to stderr.
    opt.LogToStandardErrorThreshold = LogLevel.Trace;
});

var dataDir = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
    "TaskManagerMcp");
Directory.CreateDirectory(dataDir);
var dbPath = Path.Combine(dataDir, "tasks.db");

builder.Services.AddDbContext<TaskDbContext>(opt =>
{
    opt.UseSqlite($"Data Source={dbPath}");
});

var taskApiBaseUrl = builder.Configuration["TaskApi:BaseUrl"] ?? "http://localhost:5002/";

builder.Services.AddHttpClient<TaskApiClient>(client =>
{
    client.BaseAddress = new Uri(taskApiBaseUrl);
});

builder.Services
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithToolsFromAssembly()
    .WithResourcesFromAssembly()
    .WithPromptsFromAssembly();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<TaskDbContext>();
    await db.Database.MigrateAsync();
}

await app.RunAsync();
