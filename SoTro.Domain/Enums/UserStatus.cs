namespace SoTro.Domain.Enums;

/// <summary>Trạng thái tài khoản.</summary>
public enum UserStatus
{
    /// <summary>Chờ xác thực</summary>
    PendingVerification,
    /// <summary>Đang hoạt động</summary>
    Active,
    /// <summary>Bị khóa</summary>
    Locked,
}
