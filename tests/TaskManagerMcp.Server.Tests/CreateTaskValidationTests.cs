using ModelContextProtocol;
using TaskManagerMcp.Contracts;
using TaskManagerMcp.Server.Api;
using TaskManagerMcp.Server.Tools;

namespace TaskManagerMcp.Server.Tests;

public class CreateTaskValidationTests
{
    private readonly FakeHttpHandler _handler = new();
    private readonly TaskApiClient _api;

    public CreateTaskValidationTests()
    {
        _api = new TaskApiClient(new HttpClient(_handler) { BaseAddress = new Uri("http://test/") });
    }

    [Theory]
    [InlineData("")]
    [InlineData("     ")]
    public async Task Rejects_empty_title_without_calling_api(string title)
    {
        var ex = await Assert.ThrowsAsync<McpException>(() =>
            TaskTools.CreateTask(_api, title, cancellationToken: TestContext.Current.CancellationToken));
        Assert.Equal("Title cannot be empty.", ex.Message);
        Assert.Empty(_handler.Requests);
    }

    [Fact]
    public async Task Rejects_task_with_too_long_title()
    {
        var title = new string('a', TaskConstants.MaxTitleLength + 1);

        var ex = await Assert.ThrowsAsync<McpException>(() =>
            TaskTools.CreateTask(_api, title, cancellationToken: TestContext.Current.CancellationToken));
        Assert.Equal($"Title cannot exceed {TaskConstants.MaxTitleLength} characters.", ex.Message);
        Assert.Empty(_handler.Requests);
    }

    [Fact]
    public async Task Rejects_task_with_dueAt_in_past()
    {
        var dueAt = DateTimeOffset.UtcNow.AddDays(-1);
        var ex = await Assert.ThrowsAsync<McpException>(() =>
            TaskTools.CreateTask(_api, "Valid Title", dueAt: dueAt, cancellationToken: TestContext.Current.CancellationToken));

        Assert.Equal("Due date cannot be in the past.", ex.Message);
        Assert.Empty(_handler.Requests);
    }
}
