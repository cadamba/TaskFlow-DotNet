namespace TaskFlow.Api.Domain.Entities;

public class AppUser
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = "Member";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<ProjectItem> OwnedProjects { get; set; } = new List<ProjectItem>();
    public ICollection<TaskItem> AssignedTasks { get; set; } = new List<TaskItem>();
}
