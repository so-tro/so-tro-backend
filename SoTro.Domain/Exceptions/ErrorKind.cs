namespace SoTro.Domain.Exceptions;

/// <summary>Nhóm lỗi nghiệp vụ, API đổi sang mã HTTP tương ứng.</summary>
public enum ErrorKind
{
    /// <summary>Dữ liệu không hợp lệ (400)</summary>
    Validation,
    /// <summary>Chưa đăng nhập hoặc thông tin đăng nhập sai (401)</summary>
    Unauthorized,
    /// <summary>Không có quyền (403)</summary>
    Forbidden,
    /// <summary>Không tìm thấy (404)</summary>
    NotFound,
    /// <summary>Xung đột dữ liệu (409)</summary>
    Conflict,
    /// <summary>Thử quá nhiều lần (429)</summary>
    TooManyRequests,
}
