using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Application.DTOs;
using TaskFlow.Api.Application.Exceptions;
using TaskFlow.Api.Application.Interfaces;
using TaskFlow.Api.Domain.Entities;
using TaskFlow.Api.Infrastructure.Data;

namespace TaskFlow.Api.Application.Services;

public class ProjectService : IProjectService
{
    private readonly AppDbContext _db;

    public ProjectService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<ProjectDto>> ListAsync(Guid userId, bool isAdmin, CancellationToken ct = default)
    {
        var query = _db.Projects.AsNoTracking();
        if (!isAdmin)
        {
            query = query.Where(p => p.OwnerId == userId || p.Tasks.Any(t => t.AssigneeId == userId));
        }

        return await query
            .OrderByDescending(p => p.CreatedAtUtc)
            .Select(p => new ProjectDto(
                p.Id,
                p.Name,
                p.Description,
                p.OwnerId,
                p.Owner != null ? p.Owner.Name : string.Empty,
                p.Tasks.Count,
                p.CreatedAtUtc
            ))
            .ToListAsync(ct);
    }

    public async Task<ProjectDto> GetByIdAsync(Guid projectId, Guid userId, bool isAdmin, CancellationToken ct = default)
    {
        var project = await _db.Projects
            .AsNoTracking()
            .Include(p => p.Owner)
            .Include(p => p.Tasks)
            .FirstOrDefaultAsync(p => p.Id == projectId, ct);

        if (project is null) throw new AppException(404, "Project not found.");
        if (!isAdmin && project.OwnerId != userId && !project.Tasks.Any(t => t.AssigneeId == userId))
        {
            throw new AppException(403, "You do not have access to this project.");
        }

        return new ProjectDto(
            project.Id,
            project.Name,
            project.Description,
            project.OwnerId,
            project.Owner?.Name ?? string.Empty,
            project.Tasks.Count,
            project.CreatedAtUtc
        );
    }

    public async Task<ProjectDto> CreateAsync(Guid userId, CreateProjectRequest request, CancellationToken ct = default)
    {
        var owner = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new AppException(404, "Owner user not found.");

        var project = new ProjectItem
        {
            Name = request.Name.Trim(),
            Description = request.Description.Trim(),
            OwnerId = userId
        };

        _db.Projects.Add(project);
        await _db.SaveChangesAsync(ct);

        return new ProjectDto(project.Id, project.Name, project.Description, project.OwnerId, owner.Name, 0, project.CreatedAtUtc);
    }

    public async Task<ProjectDto> UpdateAsync(Guid projectId, Guid userId, bool isAdmin, UpdateProjectRequest request, CancellationToken ct = default)
    {
        var project = await _db.Projects.Include(p => p.Owner).Include(p => p.Tasks).FirstOrDefaultAsync(p => p.Id == projectId, ct)
            ?? throw new AppException(404, "Project not found.");

        if (!isAdmin && project.OwnerId != userId)
        {
            throw new AppException(403, "Only the project owner or an admin can update this project.");
        }

        project.Name = request.Name.Trim();
        project.Description = request.Description.Trim();
        await _db.SaveChangesAsync(ct);

        return new ProjectDto(project.Id, project.Name, project.Description, project.OwnerId, project.Owner?.Name ?? string.Empty, project.Tasks.Count, project.CreatedAtUtc);
    }

    public async Task DeleteAsync(Guid projectId, Guid userId, bool isAdmin, CancellationToken ct = default)
    {
        var project = await _db.Projects.FirstOrDefaultAsync(p => p.Id == projectId, ct)
            ?? throw new AppException(404, "Project not found.");

        if (!isAdmin && project.OwnerId != userId)
        {
            throw new AppException(403, "Only the project owner or an admin can delete this project.");
        }

        _db.Projects.Remove(project);
        await _db.SaveChangesAsync(ct);
    }
}
