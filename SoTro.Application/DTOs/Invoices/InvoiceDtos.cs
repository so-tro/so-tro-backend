using System.ComponentModel.DataAnnotations;
using SoTro.Domain.Enums;

namespace SoTro.Application.DTOs.Invoices;

// ---- Gửi lên ----

/// <summary>Chọn kỳ để tạo nháp hoặc phát hành.</summary>
public class PeriodRequest
{
    /// <summary>Kỳ, lấy theo tháng.</summary>
    [Required]
    public DateOnly? Period { get; set; }
}

/// <summary>Khoản thêm tay vào hóa đơn nháp.</summary>
public class AdjustmentRequest
{
    /// <summary>Tên khoản, ví dụ "Sửa vòi nước".</summary>
    [Required, MaxLength(100)]
    public string Name { get; set; } = "";

    /// <summary>Số tiền, âm là giảm trừ.</summary>
    [Range(-1_000_000_000, 1_000_000_000)]
    public long Amount { get; set; }
}

/// <summary>Hủy hóa đơn đã phát hành.</summary>
public class VoidRequest
{
    /// <summary>Lý do hủy.</summary>
    [Required, MaxLength(200)]
    public string Reason { get; set; } = "";
}

// ---- Trả về ----

/// <summary>Một hóa đơn trong danh sách. Outdated: nháp lệch với số liệu hiện tại.</summary>
public record InvoiceSummaryDto(
    Guid Id, string RoomCode, string TenantName, InvoiceStatus Status, long Total, string? Code,
    DateOnly? DueDate, bool Overdue, bool Outdated);

/// <summary>
/// Hóa đơn của một nhà trong một kỳ. PendingRooms: phòng đủ số nhưng chưa có hóa đơn.
/// MissingRooms: phòng chưa tính được tiền. DueDate: hạn nếu phát hành bây giờ.
/// </summary>
public record InvoiceListDto(
    DateOnly Period, int PendingRooms, int MissingRooms, string? BillingNotice, DateOnly? DueDate,
    bool HasBankAccount, IReadOnlyList<InvoiceSummaryDto> Invoices);

/// <summary>Một dòng tiền.</summary>
public record InvoiceLineDto(
    Guid Id, BillLineKind Kind, string Name, decimal Quantity, string Unit, long? UnitPrice, long Amount, string? Note);

/// <summary>Thông tin chuyển khoản và chuỗi VietQR.</summary>
public record PaymentInfoDto(string BankName, string AccountNumber, string AccountName, string Content, string QrImageUrl);

/// <summary>Chi tiết hóa đơn.</summary>
public record InvoiceDto(
    Guid Id, DateOnly Period, InvoiceStatus Status, string RoomCode, string TenantName, string? PropertyName,
    long Total, string? Code, string? PublicToken, DateOnly? DueDate, bool Overdue, bool Outdated,
    string? VoidReason, PaymentInfoDto? Payment, IReadOnlyList<InvoiceLineDto> Lines);

/// <summary>Hóa đơn cho người thuê xem qua link, không có mã định danh nội bộ.</summary>
public record PublicInvoiceDto(
    DateOnly Period, InvoiceStatus Status, string PropertyName, string RoomCode, string TenantName,
    string Code, DateOnly DueDate, long Total, PaymentInfoDto? Payment, IReadOnlyList<InvoiceLineDto> Lines);
