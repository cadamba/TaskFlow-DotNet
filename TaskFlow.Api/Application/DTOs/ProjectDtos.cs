using System.ComponentModel.DataAnnotations;

namespace TaskFlow.Api.Application.DTOs;

public record CreateProjectRequest(
    [Required, MaxLength(100)] string Name,
    [MaxLength(500)] string Description = ""
);

public record UpdateProjectRequest(
    [Required, MaxLength(100)] string Name,
    [MaxLength(500)] string Description = ""
);

public record ProjectDto(
    Guid Id,
    string Name,
    string Description,
    Guid OwnerId,
    string OwnerName,
    int TaskCount,
    DateTime CreatedAtUtc
);
