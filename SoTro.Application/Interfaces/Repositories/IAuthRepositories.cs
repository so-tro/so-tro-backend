using SoTro.Domain.Entities;
using SoTro.Domain.Enums;

namespace SoTro.Application.Interfaces.Repositories;

/// <summary>Lưu thay đổi xuống database.</summary>
public interface IUnitOfWork
{
    /// <summary>Lưu mọi thay đổi đang chờ.</summary>
    Task<int> SaveChangesAsync(CancellationToken ct = default);

    /// <summary>
    /// Chạy nhiều lần lưu như một thao tác: lỗi thì hoàn tác hết. commit = false để xem trước
    /// kết quả rồi hoàn tác.
    /// </summary>
    Task<T> InTransactionAsync<T>(Func<Task<T>> action, bool commit, CancellationToken ct);
}

/// <summary>Truy vấn tài khoản.</summary>
public interface IUserRepository
{
    /// <summary>Tìm theo Id.</summary>
    Task<User?> GetByIdAsync(Guid id, CancellationToken ct);

    /// <summary>Tìm theo email (không phân biệt hoa thường).</summary>
    Task<User?> GetByEmailAsync(string email, CancellationToken ct);

    /// <summary>Tìm theo số điện thoại đã chuẩn hóa.</summary>
    Task<User?> GetByPhoneAsync(string phone, CancellationToken ct);

    /// <summary>Tìm theo mã định danh Google.</summary>
    Task<User?> GetByGoogleSubjectAsync(string subject, CancellationToken ct);

    /// <summary>Email đã được dùng chưa.</summary>
    Task<bool> EmailExistsAsync(string email, CancellationToken ct);

    /// <summary>Số điện thoại đã được dùng chưa.</summary>
    Task<bool> PhoneExistsAsync(string phone, CancellationToken ct);

    /// <summary>Thêm tài khoản (chưa lưu).</summary>
    void Add(User user);
}

/// <summary>Ghi lịch sử đăng nhập.</summary>
public interface ILoginEventRepository
{
    /// <summary>Thêm một lần đăng nhập (chưa lưu).</summary>
    void Add(LoginEvent item);
}

/// <summary>Truy vấn refresh token.</summary>
public interface IRefreshTokenRepository
{
    /// <summary>Tìm theo bản băm, kèm tài khoản.</summary>
    Task<RefreshToken?> GetByHashAsync(string tokenHash, CancellationToken ct);

    /// <summary>Thêm token (chưa lưu).</summary>
    void Add(RefreshToken token);

    /// <summary>Thu hồi mọi token còn hiệu lực của tài khoản, ghi ngay vào database.</summary>
    Task RevokeAllActiveAsync(Guid userId, DateTimeOffset now, CancellationToken ct);
}

/// <summary>Truy vấn mã dùng một lần.</summary>
public interface IUserTokenRepository
{
    /// <summary>Tìm mã còn dùng được (chưa dùng, chưa hết hạn), kèm tài khoản.</summary>
    Task<UserToken?> GetUsableAsync(
        string tokenHash, UserTokenPurpose purpose, DateTimeOffset now, CancellationToken ct);

    /// <summary>Thời điểm tạo mã gần nhất, null nếu chưa có.</summary>
    Task<DateTimeOffset?> GetLatestCreatedAtAsync(Guid userId, UserTokenPurpose purpose, CancellationToken ct);

    /// <summary>Đánh dấu đã dùng mọi mã chưa dùng của tài khoản cho mục đích này, ghi ngay vào database.</summary>
    Task InvalidateUnusedAsync(Guid userId, UserTokenPurpose purpose, DateTimeOffset now, CancellationToken ct);

    /// <summary>Thêm mã (chưa lưu).</summary>
    void Add(UserToken token);
}
