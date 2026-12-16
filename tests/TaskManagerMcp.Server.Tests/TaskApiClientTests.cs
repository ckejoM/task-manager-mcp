using System.Net;
using TaskManagerMcp.Contracts;
using TaskManagerMcp.Server.Api;

namespace TaskManagerMcp.Server.Tests;

public class TaskApiClientTests
{
    private static TaskApiClient CreateClient(FakeHttpHandler handler) =>
        new TaskApiClient(new HttpClient(handler) { BaseAddress = new Uri("http://test/") });

    [Fact]
    public async Task GetAsync_returns_null_on_404()
    {
        var handler = new FakeHttpHandler(System.Net.HttpStatusCode.NotFound);
        var api = CreateClient(handler);

        var result = await api.GetAsync(1, TestContext.Current.CancellationToken);

        Assert.Null(result);
    }

    [Fact]
    public async Task DeleteAsync_returns_false_on_404()
    {
        var handler = new FakeHttpHandler(System.Net.HttpStatusCode.NotFound);
        var api = CreateClient(handler);
        var result = await api.DeleteAsync(1, TestContext.Current.CancellationToken);
        Assert.False(result);
    }

    [Fact]
    public async Task GetAsync_parses_task_json_on_200()
    {
        const string json = """
        {
          "id": 7,
          "title": "Write tests",
          "description": null,
          "priority": "High",
          "dueAt": null,
          "createdAt": "2026-12-01T10:00:00+00:00",
          "completedAt": null
        }
        """;

        var handler = new FakeHttpHandler(HttpStatusCode.OK, json);
        var api = CreateClient(handler);

        var result = await api.GetAsync(7, TestContext.Current.CancellationToken);

        Assert.NotNull(result);
        Assert.Equal(7, result.Id);
        Assert.Equal("Write tests", result.Title);
        Assert.Equal(TaskPriority.High, result.Priority);
    }

    [Fact]
    public async Task GetAsync_throws_on_500()
    {
        var handler = new FakeHttpHandler(HttpStatusCode.InternalServerError);
        var api = CreateClient(handler);

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            api.GetAsync(1, TestContext.Current.CancellationToken));
    }
}
