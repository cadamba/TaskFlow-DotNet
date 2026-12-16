using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Application.DTOs;
using TaskFlow.Api.Application.Exceptions;
using TaskFlow.Api.Application.Interfaces;
using TaskFlow.Api.Domain.Entities;
using TaskFlow.Api.Hubs;
using TaskFlow.Api.Infrastructure.Data;

namespace TaskFlow.Api.Application.Services;

public class TaskService : ITaskService
{
    private readonly AppDbContext _db;
    private readonly IHubContext<TaskHub> _hub;

    public TaskService(AppDbContext db, IHubContext<TaskHub> hub)
    {
        _db = db;
        _hub = hub;
    }

    public async Task<PagedResponse<TaskDto>> ListAsync(Guid projectId, Guid userId, bool isAdmin, TaskQueryParams query, CancellationToken ct = default)
    {
        await RequireProjectAccessAsync(projectId, userId, isAdmin, ct);

        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var itemsQuery = _db.Tasks.AsNoTracking().Where(t => t.ProjectId == projectId);
        if (query.Status.HasValue) itemsQuery = itemsQuery.Where(t => t.Status == query.Status.Value);
        if (query.Priority.HasValue) itemsQuery = itemsQuery.Where(t => t.Priority == query.Priority.Value);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            itemsQuery = itemsQuery.Where(t => t.Title.ToLower().Contains(term) || t.Description.ToLower().Contains(term));
        }

        var total = await itemsQuery.CountAsync(ct);
        var items = await itemsQuery
            .OrderByDescending(t => t.UpdatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(t => new TaskDto(
                t.Id,
                t.ProjectId,
                t.Title,
                t.Description,
                t.Status.ToString(),
                t.Priority.ToString(),
                t.DueDateUtc,
                t.AssigneeId,
                t.Assignee != null ? t.Assignee.Name : null,
                t.CreatedAtUtc,
                t.UpdatedAtUtc
            ))
            .ToListAsync(ct);

        return new PagedResponse<TaskDto>(items, total, page, pageSize);
    }

    public async Task<TaskDto> CreateAsync(Guid projectId, Guid userId, bool isAdmin, CreateTaskRequest request, CancellationToken ct = default)
    {
        var project = await RequireProjectAccessAsync(projectId, userId, isAdmin, ct);
        if (!isAdmin && project.OwnerId != userId)
        {
            throw new AppException(403, "Only the project owner or an admin can add tasks.");
        }

        AppUser? assignee = null;
        if (request.AssigneeId.HasValue)
        {
            assignee = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == request.AssigneeId.Value, ct)
                ?? throw new AppException(404, "Assignee not found.");
        }

        var task = new TaskItem
        {
            ProjectId = projectId,
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            Priority = request.Priority,
            DueDateUtc = request.DueDateUtc,
            AssigneeId = request.AssigneeId
        };

        _db.Tasks.Add(task);
        await _db.SaveChangesAsync(ct);

        var dto = ToDto(task, assignee?.Name);
        await _hub.Clients.Group(TaskHub.ProjectGroup(projectId)).SendAsync("TaskCreated", dto, ct);
        return dto;
    }

    public async Task<TaskDto> UpdateAsync(Guid taskId, Guid userId, bool isAdmin, UpdateTaskRequest request, CancellationToken ct = default)
    {
        var task = await _db.Tasks.Include(t => t.Project).Include(t => t.Assignee).FirstOrDefaultAsync(t => t.Id == taskId, ct)
            ?? throw new AppException(404, "Task not found.");

        if (!isAdmin && task.Project?.OwnerId != userId && task.AssigneeId != userId)
        {
            throw new AppException(403, "You do not have permission to update this task.");
        }

        if (request.Title is not null)
        {
            var title = request.Title.Trim();
            if (string.IsNullOrEmpty(title)) throw new AppException(400, "Task title cannot be empty.");
            task.Title = title;
        }
        if (request.Description is not null) task.Description = request.Description.Trim();
        if (request.Status.HasValue) task.Status = request.Status.Value;
        if (request.Priority.HasValue) task.Priority = request.Priority.Value;
        if (request.DueDateUtc.HasValue) task.DueDateUtc = request.DueDateUtc;

        string? assigneeName = task.Assignee?.Name;
        if (request.AssigneeId.HasValue)
        {
            var assignee = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == request.AssigneeId.Value, ct)
                ?? throw new AppException(404, "Assignee not found.");
            task.AssigneeId = assignee.Id;
            assigneeName = assignee.Name;
        }

        task.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        var dto = ToDto(task, assigneeName);
        await _hub.Clients.Group(TaskHub.ProjectGroup(task.ProjectId)).SendAsync("TaskUpdated", dto, ct);
        return dto;
    }

    public async Task DeleteAsync(Guid taskId, Guid userId, bool isAdmin, CancellationToken ct = default)
    {
        var task = await _db.Tasks.Include(t => t.Project).FirstOrDefaultAsync(t => t.Id == taskId, ct)
            ?? throw new AppException(404, "Task not found.");

        if (!isAdmin && task.Project?.OwnerId != userId)
        {
            throw new AppException(403, "Only the project owner or an admin can delete tasks.");
        }

        _db.Tasks.Remove(task);
        await _db.SaveChangesAsync(ct);

        await _hub.Clients.Group(TaskHub.ProjectGroup(task.ProjectId)).SendAsync("TaskDeleted", new { taskId, projectId = task.ProjectId }, ct);
    }

    private async Task<ProjectItem> RequireProjectAccessAsync(Guid projectId, Guid userId, bool isAdmin, CancellationToken ct)
    {
        var project = await _db.Projects.AsNoTracking().Include(p => p.Tasks).FirstOrDefaultAsync(p => p.Id == projectId, ct)
            ?? throw new AppException(404, "Project not found.");

        if (!isAdmin && project.OwnerId != userId && !project.Tasks.Any(t => t.AssigneeId == userId))
        {
            throw new AppException(403, "You do not have access to this project.");
        }
        return project;
    }

    private static TaskDto ToDto(TaskItem t, string? assigneeName) =>
        new(t.Id, t.ProjectId, t.Title, t.Description, t.Status.ToString(), t.Priority.ToString(), t.DueDateUtc, t.AssigneeId, assigneeName, t.CreatedAtUtc, t.UpdatedAtUtc);
}
