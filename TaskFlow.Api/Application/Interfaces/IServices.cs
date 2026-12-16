using TaskFlow.Api.Application.DTOs;
using TaskFlow.Api.Domain.Entities;

namespace TaskFlow.Api.Application.Interfaces;

public interface ITokenService
{
    string CreateToken(AppUser user);
}

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default);
    Task<UserDto> GetCurrentUserAsync(Guid userId, CancellationToken ct = default);
}

public interface IProjectService
{
    Task<IReadOnlyList<ProjectDto>> ListAsync(Guid userId, bool isAdmin, CancellationToken ct = default);
    Task<ProjectDto> GetByIdAsync(Guid projectId, Guid userId, bool isAdmin, CancellationToken ct = default);
    Task<ProjectDto> CreateAsync(Guid userId, CreateProjectRequest request, CancellationToken ct = default);
    Task<ProjectDto> UpdateAsync(Guid projectId, Guid userId, bool isAdmin, UpdateProjectRequest request, CancellationToken ct = default);
    Task DeleteAsync(Guid projectId, Guid userId, bool isAdmin, CancellationToken ct = default);
}

public interface ITaskService
{
    Task<PagedResponse<TaskDto>> ListAsync(Guid projectId, Guid userId, bool isAdmin, TaskQueryParams query, CancellationToken ct = default);
    Task<TaskDto> CreateAsync(Guid projectId, Guid userId, bool isAdmin, CreateTaskRequest request, CancellationToken ct = default);
    Task<TaskDto> UpdateAsync(Guid taskId, Guid userId, bool isAdmin, UpdateTaskRequest request, CancellationToken ct = default);
    Task DeleteAsync(Guid taskId, Guid userId, bool isAdmin, CancellationToken ct = default);
}
