using SoTro.Application.Interfaces.Repositories;
using SoTro.Application.Interfaces.Services;
using SoTro.Domain.Entities;
using SoTro.Domain.Enums;

namespace SoTro.Application.Services;

/// <summary>Tạo tài khoản quản trị từ cấu hình, vì admin không có trang đăng ký.</summary>
public class AdminSeeder(IUserRepository users, IUnitOfWork unitOfWork, IPasswordHasher hasher, TimeProvider clock)
{
    /// <summary>Mật khẩu admin phải dài hơn mật khẩu thường.</summary>
    public const int MinPasswordLength = 12;

    /// <summary>
    /// Tạo admin nếu email chưa có tài khoản. Email đã có thì giữ nguyên, không nâng quyền và không đổi mật khẩu.
    /// Trả về true khi vừa tạo.
    /// </summary>
    public async Task<bool> EnsureAsync(string email, string password, CancellationToken ct)
    {
        if (password.Length < MinPasswordLength)
            throw new InvalidOperationException($"Admin:Password phải có ít nhất {MinPasswordLength} ký tự.");

        email = email.Trim().ToLowerInvariant();
        if (await users.EmailExistsAsync(email, ct)) return false;

        users.Add(new User
        {
            Id = Guid.NewGuid(),
            Email = email,
            PasswordHash = hasher.Hash(password),
            SecurityStamp = Guid.NewGuid().ToString("N"),
            FullName = "Quản trị viên",
            Role = UserRole.Admin,
            Status = UserStatus.Active,
            EmailConfirmedAt = clock.GetUtcNow(),
        });
        await unitOfWork.SaveChangesAsync(ct);
        return true;
    }
}
