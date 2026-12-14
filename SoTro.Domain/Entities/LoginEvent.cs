using System.Net;
using SoTro.Domain.Common;
using SoTro.Domain.Enums;

namespace SoTro.Domain.Entities;

/// <summary>Một lần đăng nhập vào tài khoản có thật, thành công hoặc không. Chỉ thêm, không sửa.</summary>
public class LoginEvent : AuditableEntity
{
    /// <summary>Khóa chính.</summary>
    public Guid Id { get; set; }

    /// <summary>Tài khoản được đăng nhập.</summary>
    public Guid UserId { get; set; }

    /// <summary>Kết quả.</summary>
    public LoginResult Result { get; set; }

    /// <summary>Cách đăng nhập.</summary>
    public LoginMethod Method { get; set; }

    /// <summary>Địa chỉ IP.</summary>
    public IPAddress? Ip { get; set; }

    /// <summary>Chuỗi nhận diện trình duyệt và thiết bị.</summary>
    public string? UserAgent { get; set; }

    /// <summary>Tài khoản.</summary>
    public User User { get; set; } = null!;
}
