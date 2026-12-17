using SoTro.Domain.Common;
using SoTro.Domain.Enums;

namespace SoTro.Domain.Entities;

/// <summary>Kết nối nhận biến động số dư của một chủ trọ. Mỗi chủ trọ có một kết nối.</summary>
public class BankFeedIntegration : AuditableEntity
{
    /// <summary>Khóa chính, nằm trong địa chỉ webhook.</summary>
    public Guid Id { get; set; }

    /// <summary>Chủ trọ sở hữu.</summary>
    public Guid OwnerId { get; set; }

    /// <summary>Nhà cung cấp.</summary>
    public BankFeedProvider Provider { get; set; }

    /// <summary>Bản băm SHA-256 của khóa bí mật. Khóa gốc chỉ hiện một lần khi tạo. Rỗng là đã ngắt kết nối.</summary>
    public string SecretHash { get; set; } = null!;

    /// <summary>Lần cuối nhận được giao dịch.</summary>
    public DateTimeOffset? LastReceivedAt { get; set; }
}

/// <summary>Một giao dịch tiền vào hoặc ra do ngân hàng báo về. Chỉ thêm, chỉ đổi kết quả đối soát.</summary>
public class BankTransaction : AuditableEntity
{
    /// <summary>Khóa chính.</summary>
    public Guid Id { get; set; }

    /// <summary>Chủ trọ sở hữu.</summary>
    public Guid OwnerId { get; set; }

    /// <summary>Kết nối đã báo giao dịch này.</summary>
    public Guid IntegrationId { get; set; }

    /// <summary>Mã giao dịch bên nhà cung cấp, dùng chống ghi trùng.</summary>
    public string ExternalId { get; set; } = null!;

    /// <summary>Số tài khoản nhận tiền.</summary>
    public string? AccountNumber { get; set; }

    /// <summary>Số tiền (đồng).</summary>
    public long Amount { get; set; }

    /// <summary>Nội dung chuyển khoản.</summary>
    public string Content { get; set; } = "";

    /// <summary>Thời điểm giao dịch.</summary>
    public DateTimeOffset TransferredAt { get; set; }

    /// <summary>Kết quả đối soát.</summary>
    public BankTransactionStatus Status { get; set; }

    /// <summary>Lý do chưa khớp hoặc bỏ qua. Null khi đã khớp.</summary>
    public BankTransactionReason? Reason { get; set; }

    /// <summary>Hóa đơn đã khớp. Null khi chưa khớp.</summary>
    public Guid? InvoiceId { get; set; }

    /// <summary>Dữ liệu gốc nhà cung cấp gửi, để tra lại khi cần.</summary>
    public string? RawPayload { get; set; }
}
