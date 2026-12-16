using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Api.Application.DTOs;
using TaskFlow.Api.Application.Exceptions;
using TaskFlow.Api.Application.Interfaces;

namespace TaskFlow.Api.Controllers;

[ApiController]
[Authorize]
public class TasksController : ControllerBase
{
    private readonly ITaskService _tasks;

    public TasksController(ITaskService tasks)
    {
        _tasks = tasks;
    }

    [HttpGet("api/projects/{projectId:guid}/tasks")]
    public async Task<ActionResult<PagedResponse<TaskDto>>> List(Guid projectId, [FromQuery] TaskQueryParams query, CancellationToken ct)
    {
        var (userId, isAdmin) = CurrentUser();
        return Ok(await _tasks.ListAsync(projectId, userId, isAdmin, query, ct));
    }

    [HttpPost("api/projects/{projectId:guid}/tasks")]
    public async Task<ActionResult<TaskDto>> Create(Guid projectId, [FromBody] CreateTaskRequest request, CancellationToken ct)
    {
        var (userId, isAdmin) = CurrentUser();
        var created = await _tasks.CreateAsync(projectId, userId, isAdmin, request, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPatch("api/tasks/{taskId:guid}")]
    public async Task<ActionResult<TaskDto>> Update(Guid taskId, [FromBody] UpdateTaskRequest request, CancellationToken ct)
    {
        var (userId, isAdmin) = CurrentUser();
        return Ok(await _tasks.UpdateAsync(taskId, userId, isAdmin, request, ct));
    }

    [HttpDelete("api/tasks/{taskId:guid}")]
    public async Task<IActionResult> Delete(Guid taskId, CancellationToken ct)
    {
        var (userId, isAdmin) = CurrentUser();
        await _tasks.DeleteAsync(taskId, userId, isAdmin, ct);
        return NoContent();
    }

    private (Guid UserId, bool IsAdmin) CurrentUser()
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(sub, out var userId)) throw new AppException(401, "Invalid user token.");
        return (userId, User.IsInRole("Admin"));
    }
}
