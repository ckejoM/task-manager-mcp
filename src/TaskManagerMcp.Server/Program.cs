using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TaskManagerMcp.Server.Api;

var builder = Host.CreateApplicationBuilder(args);

builder.Logging.AddConsole(opt =>
{
    // stdout is the MCP JSON-RPC pipe. All logs must go to stderr.
    opt.LogToStandardErrorThreshold = LogLevel.Trace;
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

await app.RunAsync();
