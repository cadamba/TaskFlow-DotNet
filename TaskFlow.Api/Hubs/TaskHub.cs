using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Infrastructure.Data;

namespace TaskFlow.Api.Hubs;

[Authorize]
public class TaskHub : Hub
{
    private readonly AppDbContext _db;

    public TaskHub(AppDbContext db)
    {
        _db = db;
    }

    public static string ProjectGroup(Guid projectId) => $"project:{projectId}";

    public async Task JoinProject(Guid projectId)
    {
        var userIdStr = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdStr, out var userId))
        {
            throw new HubException("Unauthorized");
        }

        var isAdmin = Context.User?.IsInRole("Admin") ?? false;
        var hasAccess = isAdmin || await _db.Projects.AsNoTracking()
            .AnyAsync(p => p.Id == projectId && (p.OwnerId == userId || p.Tasks.Any(t => t.AssigneeId == userId)));

        if (!hasAccess)
        {
            throw new HubException("You do not have access to this project.");
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, ProjectGroup(projectId));
    }

    public async Task LeaveProject(Guid projectId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, ProjectGroup(projectId));
    }
}
