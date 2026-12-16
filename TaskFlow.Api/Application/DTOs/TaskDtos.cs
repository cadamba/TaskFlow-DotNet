using System.ComponentModel.DataAnnotations;
using TaskFlow.Api.Domain.Entities;

namespace TaskFlow.Api.Application.DTOs;

public record CreateTaskRequest(
    [Required, MaxLength(140)] string Title,
    [MaxLength(1000)] string Description = "",
    TaskPriority Priority = TaskPriority.Medium,
    DateTime? DueDateUtc = null,
    Guid? AssigneeId = null
);

public record UpdateTaskRequest(
    [MaxLength(140)] string? Title = null,
    [MaxLength(1000)] string? Description = null,
    WorkStatus? Status = null,
    TaskPriority? Priority = null,
    DateTime? DueDateUtc = null,
    Guid? AssigneeId = null
);

public record TaskDto(
    Guid Id,
    Guid ProjectId,
    string Title,
    string Description,
    string Status,
    string Priority,
    DateTime? DueDateUtc,
    Guid? AssigneeId,
    string? AssigneeName,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc
);

public record TaskQueryParams(
    WorkStatus? Status = null,
    TaskPriority? Priority = null,
    string? Search = null,
    int Page = 1,
    int PageSize = 20
);

public record PagedResponse<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize);
