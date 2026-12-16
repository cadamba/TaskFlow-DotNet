using System.ComponentModel.DataAnnotations;

namespace TaskFlow.Api.Application.DTOs;

public record RegisterRequest(
    [Required, MaxLength(80)] string Name,
    [Required, EmailAddress, MaxLength(120)] string Email,
    [Required, MinLength(8), MaxLength(100)] string Password
);

public record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password
);

public record UserDto(Guid Id, string Name, string Email, string Role, DateTime CreatedAtUtc);

public record AuthResponse(string Token, UserDto User);
