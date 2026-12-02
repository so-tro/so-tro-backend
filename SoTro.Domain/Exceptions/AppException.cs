namespace SoTro.Domain.Exceptions;

/// <summary>Lỗi nghiệp vụ có chủ đích, trả về cho client dưới dạng ProblemDetails.</summary>
/// <param name="kind">Nhóm lỗi, quyết định mã HTTP.</param>
/// <param name="code">Mã lỗi ngắn để frontend phân biệt, ví dụ "email_taken".</param>
/// <param name="message">Thông báo hiển thị cho người dùng.</param>
/// <param name="errors">Lỗi theo từng trường, dùng cho lỗi dữ liệu.</param>
public class AppException(
    ErrorKind kind, string code, string message, IDictionary<string, string[]>? errors = null)
    : Exception(message)
{
    /// <summary>Nhóm lỗi.</summary>
    public ErrorKind Kind { get; } = kind;

    /// <summary>Mã lỗi ngắn cho frontend.</summary>
    public string Code { get; } = code;

    /// <summary>Lỗi theo từng trường. Null nếu không có.</summary>
    public IDictionary<string, string[]>? Errors { get; } = errors;
}
