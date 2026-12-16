using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Application.DTOs;
using TaskFlow.Api.Application.Exceptions;
using TaskFlow.Api.Application.Interfaces;
using TaskFlow.Api.Domain.Entities;
using TaskFlow.Api.Infrastructure.Data;

namespace TaskFlow.Api.Application.Services;

public class AuthService : IAuthService
{
    private readonly AppDbContext _db;
    private readonly ITokenService _tokens;
    private readonly PasswordHasher<AppUser> _hasher = new();

    public AuthService(AppDbContext db, ITokenService tokens)
    {
        _db = db;
        _tokens = tokens;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (await _db.Users.AnyAsync(u => u.Email == email, ct))
        {
            throw new AppException(409, "An account with this email already exists.");
        }

        var user = new AppUser
        {
            Name = request.Name.Trim(),
            Email = email,
            Role = "Member"
        };
        user.PasswordHash = _hasher.HashPassword(user, request.Password);

        _db.Users.Add(user);
        await _db.SaveChangesAsync(ct);

        return new AuthResponse(_tokens.CreateToken(user), ToDto(user));
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);
        if (user is null)
        {
            throw new AppException(401, "Invalid email or password.");
        }

        var verification = _hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (verification == PasswordVerificationResult.Failed)
        {
            throw new AppException(401, "Invalid email or password.");
        }

        return new AuthResponse(_tokens.CreateToken(user), ToDto(user));
    }

    public async Task<UserDto> GetCurrentUserAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null) throw new AppException(404, "User not found.");
        return ToDto(user);
    }

    private static UserDto ToDto(AppUser user) => new(user.Id, user.Name, user.Email, user.Role, user.CreatedAtUtc);
}
