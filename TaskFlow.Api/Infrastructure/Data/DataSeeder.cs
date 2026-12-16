using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Domain.Entities;

namespace TaskFlow.Api.Infrastructure.Data;

public static class DataSeeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        if (await db.Users.AnyAsync()) return;

        var hasher = new PasswordHasher<AppUser>();
        var admin = new AppUser { Name = "Ankit Srivastava", Email = "admin@taskflow.dev", Role = "Admin" };
        admin.PasswordHash = hasher.HashPassword(admin, "Password123!");

        var member = new AppUser { Name = "Asha Rao", Email = "member@taskflow.dev", Role = "Member" };
        member.PasswordHash = hasher.HashPassword(member, "Password123!");

        db.Users.AddRange(admin, member);

        var project = new ProjectItem
        {
            Name = "TaskFlow Core Platform",
            Description = "ASP.NET Core 8 Web API with EF Core, JWT auth, and SignalR live updates",
            Owner = admin
        };
        db.Projects.Add(project);

        db.Tasks.AddRange(
            new TaskItem
            {
                Title = "Configure JWT authentication & RBAC",
                Description = "Secure all project and task endpoints with bearer tokens.",
                Status = WorkStatus.Done,
                Priority = TaskPriority.High,
                Project = project,
                Assignee = admin
            },
            new TaskItem
            {
                Title = "Add SignalR real-time task notifications",
                Description = "Broadcast task changes to connected project members.",
                Status = WorkStatus.InProgress,
                Priority = TaskPriority.Medium,
                Project = project,
                Assignee = member
            }
        );

        await db.SaveChangesAsync();
    }
}
