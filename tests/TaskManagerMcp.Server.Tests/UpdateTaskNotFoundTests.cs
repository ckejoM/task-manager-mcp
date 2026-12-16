using ModelContextProtocol;
using System.Net;
using TaskManagerMcp.Server.Api;
using TaskManagerMcp.Server.Tools;

namespace TaskManagerMcp.Server.Tests;

public class UpdateTaskNotFoundTests
{
    [Fact]
    public async Task UpdateTask_throws_not_found_when_api_returns_404()
    {
        var handler = new FakeHttpHandler(HttpStatusCode.NotFound);
        var api = new TaskApiClient(new HttpClient(handler) { BaseAddress = new Uri("http://test/") });

        var ex = await Assert.ThrowsAsync<McpException>(() =>
            TaskTools.UpdateTask(api, 1, title: "New title", cancellationToken: TestContext.Current.CancellationToken));
        Assert.Equal("Task 1 not found. Use list_tasks to see valid ids.", ex.Message);
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task CompleteTask_throws_not_found_when_api_returns_404()
    {
        var handler = new FakeHttpHandler(HttpStatusCode.NotFound);
        var api = new TaskApiClient(new HttpClient(handler) { BaseAddress = new Uri("http://test/") });

        var ex = await Assert.ThrowsAsync<McpException>(() =>
            TaskTools.CompleteTask(api, 1, cancellationToken: TestContext.Current.CancellationToken));
        Assert.Equal("Task 1 not found. Use list_tasks to see valid ids.", ex.Message);
        Assert.Single(handler.Requests);
    }
}