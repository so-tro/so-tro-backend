using Microsoft.EntityFrameworkCore;
using SoTro.Application.Interfaces.Repositories;
using SoTro.Domain.Entities;
using SoTro.Domain.Enums;
using SoTro.Infrastructure.Data;

namespace SoTro.Infrastructure.Repositories;

/// <summary>Truy vấn tài khoản.</summary>
public class UserRepository(AppDbContext db) : IUserRepository
{
    /// <inheritdoc/>
    public Task<User?> GetByIdAsync(Guid id, CancellationToken ct) =>
        db.Users.FirstOrDefaultAsync(user => user.Id == id, ct);

    /// <inheritdoc/>
    public Task<User?> GetByEmailAsync(string email, CancellationToken ct) =>
        db.Users.FirstOrDefaultAsync(user => user.Email == email, ct);

    /// <inheritdoc/>
    public Task<User?> GetByPhoneAsync(string phone, CancellationToken ct) =>
        db.Users.FirstOrDefaultAsync(user => user.Phone == phone, ct);

    /// <inheritdoc/>
    public Task<User?> GetByGoogleSubjectAsync(string subject, CancellationToken ct) =>
        db.Users.FirstOrDefaultAsync(user => user.GoogleSubject == subject, ct);

    /// <inheritdoc/>
    public Task<bool> EmailExistsAsync(string email, CancellationToken ct) =>
        db.Users.AnyAsync(user => user.Email == email, ct);

    /// <inheritdoc/>
    public Task<bool> PhoneExistsAsync(string phone, CancellationToken ct) =>
        db.Users.AnyAsync(user => user.Phone == phone, ct);

    /// <inheritdoc/>
    public void Add(User user) => db.Users.Add(user);
}

/// <summary>Truy vấn refresh token.</summary>
public class RefreshTokenRepository(AppDbContext db) : IRefreshTokenRepository
{
    /// <inheritdoc/>
    public Task<RefreshToken?> GetByHashAsync(string tokenHash, CancellationToken ct) =>
        db.RefreshTokens.Include(token => token.User).FirstOrDefaultAsync(token => token.TokenHash == tokenHash, ct);

    /// <inheritdoc/>
    public void Add(RefreshToken token) => db.RefreshTokens.Add(token);

    /// <inheritdoc/>
    public Task RevokeAllActiveAsync(Guid userId, DateTimeOffset now, CancellationToken ct) =>
        db.RefreshTokens
            .Where(token => token.UserId == userId && token.RevokedAt == null)
            .ExecuteUpdateAsync(set => set
                .SetProperty(token => token.RevokedAt, now)
                .SetProperty(token => token.UpdatedAt, now), ct);
}

/// <summary>Truy vấn mã dùng một lần.</summary>
public class UserTokenRepository(AppDbContext db) : IUserTokenRepository
{
    /// <inheritdoc/>
    public Task<UserToken?> GetUsableAsync(
        string tokenHash, UserTokenPurpose purpose, DateTimeOffset now, CancellationToken ct) =>
        db.UserTokens.Include(token => token.User).FirstOrDefaultAsync(
            token => token.TokenHash == tokenHash && token.Purpose == purpose
                     && token.UsedAt == null && token.ExpiresAt > now, ct);

    /// <inheritdoc/>
    public async Task<DateTimeOffset?> GetLatestCreatedAtAsync(
        Guid userId, UserTokenPurpose purpose, CancellationToken ct) =>
        await db.UserTokens
            .Where(token => token.UserId == userId && token.Purpose == purpose)
            .OrderByDescending(token => token.CreatedAt)
            .Select(token => (DateTimeOffset?)token.CreatedAt)
            .FirstOrDefaultAsync(ct);

    /// <inheritdoc/>
    public Task InvalidateUnusedAsync(Guid userId, UserTokenPurpose purpose, DateTimeOffset now, CancellationToken ct) =>
        db.UserTokens
            .Where(token => token.UserId == userId && token.Purpose == purpose && token.UsedAt == null)
            .ExecuteUpdateAsync(set => set
                .SetProperty(token => token.UsedAt, now)
                .SetProperty(token => token.UpdatedAt, now), ct);

    /// <inheritdoc/>
    public void Add(UserToken token) => db.UserTokens.Add(token);
}
