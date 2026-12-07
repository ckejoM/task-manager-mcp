using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskManagerMcp.Api.Data;
using TaskManagerMcp.Api.DTOs;

namespace TaskManagerMcp.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TasksController(TaskDbContext context) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<TaskListResult>> List(
        [FromQuery] TaskStatusFilter status = TaskStatusFilter.Open,
        [FromQuery] int limit = 20,
        [FromQuery] int offset = 0,
        CancellationToken cancellationToken = default)
    {
        limit = Math.Clamp(limit, 1, 50);
        offset = Math.Max(offset, 0);
        var query = context.Tasks.AsNoTracking();

        query = status switch
        {
            TaskStatusFilter.Open => query.Where(t => t.CompletedAt == null),
            TaskStatusFilter.Completed => query.Where(t => t.CompletedAt != null),
            _ => query
        };

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(t => t.Id)
            .Skip(offset)
            .Take(limit)
            .ToListAsync(cancellationToken);
        return new TaskListResult(items.Select(TaskDto.From).ToList(), total, offset, limit);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TaskDto>> Get(int id, CancellationToken cancellationToken = default)
    {
        var task = await context.Tasks.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

        if (task is null)
            return NotFound();

        return TaskDto.From(task);
    }

    [HttpPost]
    public async Task<ActionResult<TaskDto>> Create(
    CreateTaskRequest request,
    CancellationToken cancellationToken = default)
    {
        if (request.DueAt < DateTimeOffset.UtcNow)
        {
            ModelState.AddModelError(nameof(request.DueAt), "Due date cannot be in the past.");
            return ValidationProblem(ModelState);
        }

        var task = new TaskItem
        {
            Title = request.Title,
            Description = request.Description,
            Priority = request.Priority,
            DueAt = request.DueAt,
            CreatedAt = DateTimeOffset.UtcNow
        };

        context.Tasks.Add(task);
        await context.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(Get), new { id = task.Id }, TaskDto.From(task));
    }
}
