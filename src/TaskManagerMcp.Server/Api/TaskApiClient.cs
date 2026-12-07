using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using TaskManagerMcp.Contracts;

namespace TaskManagerMcp.Server.Api;

public class TaskApiClient(HttpClient http)
{
    // Must match the API: camelCase JSON and enums as strings ("High").
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    public async Task<TaskListResult> ListAsync(
        TaskStatusFilter status, int limit, int offset, CancellationToken ct)
    {
        var url = $"api/tasks?status={status}&limit={limit}&offset={offset}";

        var result = await http.GetFromJsonAsync<TaskListResult>(url, JsonOptions, ct);

        return result!;
    }

    public async Task<TaskDto?> GetAsync(int id, CancellationToken ct)
    {
        using var response = await http.GetAsync($"api/tasks/{id}", ct);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<TaskDto>(JsonOptions, ct);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct)
    {
        using var response = await http.DeleteAsync($"api/tasks/{id}", ct);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return false;

        response.EnsureSuccessStatusCode();
        return true;
    }

    public async Task<TaskDto> CreateAsync(CreateTaskRequest request, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync("api/tasks", request, JsonOptions, ct);

        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<TaskDto>(JsonOptions, ct))!;
    }

    public async Task<TaskDto?> UpdateAsync(int id, UpdateTaskRequest request, CancellationToken ct)
    {
        using var response = await http.PatchAsJsonAsync($"api/tasks/{id}", request, JsonOptions, ct);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<TaskDto>(JsonOptions, ct);
    }

    public async Task<TaskDto?> CompleteAsync(int id, CancellationToken ct)
    {
        using var response = await http.PatchAsync($"api/tasks/{id}/complete", null, ct);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<TaskDto>(JsonOptions, ct);
    }
}
