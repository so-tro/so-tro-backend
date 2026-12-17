using System.ComponentModel.DataAnnotations;
using SoTro.Domain.Enums;

namespace SoTro.Application.DTOs.BankFeed;

/// <summary>Trạng thái kết nối nhận biến động số dư.</summary>
public record BankFeedStatusDto(
    bool Connected, Guid? IntegrationId, BankFeedProvider? Provider, DateTimeOffset? LastReceivedAt, int PendingCount);

/// <summary>Kết nối vừa tạo. Khóa chỉ hiện một lần, mất thì tạo lại.</summary>
public record BankFeedConnectionDto(Guid IntegrationId, BankFeedProvider Provider, string Secret);

/// <summary>Hóa đơn rút gọn để chọn khi gán giao dịch.</summary>
public record InvoiceBriefDto(Guid Id, string Code, string RoomCode, string TenantName, DateOnly Period, long Remaining);

/// <summary>Một giao dịch ngân hàng và kết quả đối soát.</summary>
public record BankTransactionDto(
    Guid Id,
    long Amount,
    string Content,
    DateTimeOffset TransferredAt,
    BankTransactionStatus Status,
    BankTransactionReason? Reason,
    InvoiceBriefDto? Invoice,
    IReadOnlyList<InvoiceBriefDto> Suggestions);

/// <summary>Gán giao dịch cho một hóa đơn, chọn theo id hoặc theo mã.</summary>
public class AssignTransactionRequest
{
    /// <summary>Id hóa đơn.</summary>
    public Guid? InvoiceId { get; set; }

    /// <summary>Mã hóa đơn, dùng khi không có id.</summary>
    [MaxLength(25)]
    public string? InvoiceCode { get; set; }
}
