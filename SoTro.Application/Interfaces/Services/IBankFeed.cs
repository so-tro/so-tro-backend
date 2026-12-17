using SoTro.Application.DTOs.Admin;
using SoTro.Application.DTOs.BankFeed;
using SoTro.Domain.Enums;

namespace SoTro.Application.Interfaces.Services;

/// <summary>Cho code không đăng nhập (webhook) chạy với dữ liệu của một chủ trọ đã xác thực bằng khóa.</summary>
public interface IOwnerScope
{
    /// <summary>Từ lúc này mọi truy vấn trong request chỉ thấy dữ liệu của chủ trọ này.</summary>
    void ActAs(Guid ownerId);
}

/// <summary>Giao dịch đã đọc ra từ dữ liệu nhà cung cấp gửi, chưa phụ thuộc định dạng của họ.</summary>
/// <param name="ExternalId">Mã giao dịch bên nhà cung cấp.</param>
/// <param name="AccountNumber">Số tài khoản nhận.</param>
/// <param name="Amount">Số tiền (đồng).</param>
/// <param name="Content">Nội dung chuyển khoản.</param>
/// <param name="TransferredAt">Thời điểm giao dịch, null nếu nhà cung cấp không báo.</param>
/// <param name="IsIncoming">Có phải tiền vào tài khoản.</param>
public record ParsedBankTransaction(
    string ExternalId, string? AccountNumber, long Amount, string Content, DateTimeOffset? TransferredAt, bool IsIncoming);

/// <summary>Một nhà cung cấp báo biến động số dư. Thêm nhà cung cấp mới chỉ cần thêm một lớp cài interface này.</summary>
public interface IBankFeedProvider
{
    /// <summary>Nhà cung cấp mà lớp này xử lý.</summary>
    BankFeedProvider Provider { get; }

    /// <summary>Lấy khóa bí mật từ header Authorization. Null nếu thiếu hoặc sai dạng.</summary>
    string? ExtractSecret(string? authorizationHeader);

    /// <summary>Đọc nội dung webhook. Ném lỗi Validation nếu thiếu trường bắt buộc.</summary>
    ParsedBankTransaction Parse(string body);
}

/// <summary>Nhận webhook từ nhà cung cấp, không cần đăng nhập mà xác thực bằng khóa.</summary>
public interface IBankWebhookService
{
    /// <summary>Xác thực khóa, ghi giao dịch và đối soát. Nhận lại giao dịch đã có thì bỏ qua.</summary>
    Task ReceiveAsync(string provider, Guid integrationId, string? authorizationHeader, string body, CancellationToken ct);
}

/// <summary>Chủ trọ quản lý kết nối và giao dịch ngân hàng.</summary>
public interface IBankFeedService
{
    /// <summary>Đã kết nối chưa và còn bao nhiêu giao dịch chờ.</summary>
    Task<BankFeedStatusDto> GetStatusAsync(CancellationToken ct);

    /// <summary>Tạo kết nối, hoặc tạo lại khóa nếu đã có. Khóa cũ ngừng dùng được ngay.</summary>
    Task<BankFeedConnectionDto> ConnectAsync(BankFeedProvider provider, CancellationToken ct);

    /// <summary>Ngắt kết nối. Giao dịch đã nhận vẫn giữ.</summary>
    Task DisconnectAsync(CancellationToken ct);

    /// <summary>Danh sách giao dịch, mới nhất trước.</summary>
    Task<PageDto<BankTransactionDto>> ListAsync(BankTransactionStatus? status, int page, CancellationToken ct);

    /// <summary>Gán giao dịch chưa khớp cho một hóa đơn và ghi thu tiền.</summary>
    Task<BankTransactionDto> AssignAsync(Guid id, AssignTransactionRequest request, CancellationToken ct);

    /// <summary>Bỏ qua giao dịch chưa khớp (không phải tiền thu trọ).</summary>
    Task<BankTransactionDto> IgnoreAsync(Guid id, CancellationToken ct);

    /// <summary>Đối soát lại giao dịch chưa khớp, dùng khi hóa đơn vừa được phát hành.</summary>
    Task<BankTransactionDto> RematchAsync(Guid id, CancellationToken ct);
}
