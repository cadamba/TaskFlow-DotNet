using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Api.Application.DTOs;
using TaskFlow.Api.Application.Exceptions;
using TaskFlow.Api.Application.Interfaces;

namespace TaskFlow.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class ProjectsController : ControllerBase
{
    private readonly IProjectService _projects;

    public ProjectsController(IProjectService projects)
    {
        _projects = projects;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProjectDto>>> List(CancellationToken ct)
    {
        var (userId, isAdmin) = CurrentUser();
        return Ok(await _projects.ListAsync(userId, isAdmin, ct));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProjectDto>> GetById(Guid id, CancellationToken ct)
    {
        var (userId, isAdmin) = CurrentUser();
        return Ok(await _projects.GetByIdAsync(id, userId, isAdmin, ct));
    }

    [HttpPost]
    public async Task<ActionResult<ProjectDto>> Create([FromBody] CreateProjectRequest request, CancellationToken ct)
    {
        var (userId, _) = CurrentUser();
        var created = await _projects.CreateAsync(userId, request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ProjectDto>> Update(Guid id, [FromBody] UpdateProjectRequest request, CancellationToken ct)
    {
        var (userId, isAdmin) = CurrentUser();
        return Ok(await _projects.UpdateAsync(id, userId, isAdmin, request, ct));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var (userId, isAdmin) = CurrentUser();
        await _projects.DeleteAsync(id, userId, isAdmin, ct);
        return NoContent();
    }

    private (Guid UserId, bool IsAdmin) CurrentUser()
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(sub, out var userId)) throw new AppException(401, "Invalid user token.");
        return (userId, User.IsInRole("Admin"));
    }
}
