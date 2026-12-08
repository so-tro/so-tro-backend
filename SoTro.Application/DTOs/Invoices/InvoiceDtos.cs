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

/// <summary>Ghi nhận một lần thu.</summary>
public class PaymentRequest
{
    /// <summary>Số tiền nhận.</summary>
    [Range(1, 1_000_000_000, ErrorMessage = "Số tiền phải lớn hơn 0.")]
    public long Amount { get; set; }

    /// <summary>Hình thức trả.</summary>
    public PaymentMethod Method { get; set; }

    /// <summary>Ngày khách trả.</summary>
    [Required]
    public DateOnly? PaidOn { get; set; }

    /// <summary>Ghi chú.</summary>
    [MaxLength(200)]
    public string? Note { get; set; }
}

// ---- Trả về ----

/// <summary>Một lần thu. Voided: đã hủy, không tính vào số đã thu.</summary>
public record PaymentDto(
    Guid Id, long Amount, PaymentMethod Method, DateOnly PaidOn, string? Note, bool Voided, string? VoidReason);

/// <summary>
/// Một phòng còn nợ. InvoiceId: hóa đơn nên thu trước. SinceDueDate: hạn của khoản nợ lâu nhất.
/// </summary>
public record DebtDto(
    Guid InvoiceId, string RoomCode, string TenantName, long Amount, DateOnly Period, DateOnly SinceDueDate,
    int DaysOverdue);

/// <summary>Công nợ của một nhà, nợ lớn đứng trước.</summary>
public record DebtListDto(long Total, IReadOnlyList<DebtDto> Debts);

/// <summary>Một hóa đơn trong danh sách. Outdated: nháp lệch với số liệu hiện tại.</summary>
public record InvoiceSummaryDto(
    Guid Id, string RoomCode, string TenantName, InvoiceStatus Status, long Total, string? Code,
    DateOnly? DueDate, bool Overdue, bool Outdated, long PaidAmount, long Remaining, bool Carried);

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
    string? VoidReason, PaymentInfoDto? Payment, IReadOnlyList<InvoiceLineDto> Lines,
    long PaidAmount, long Remaining, Guid? CarriedToInvoiceId, DateOnly? CarriedToPeriod,
    IReadOnlyList<PaymentDto> Payments);

/// <summary>Hóa đơn cho người thuê xem qua link, không có mã định danh nội bộ.</summary>
public record PublicInvoiceDto(
    DateOnly Period, InvoiceStatus Status, string PropertyName, string RoomCode, string TenantName,
    string Code, DateOnly DueDate, long Total, PaymentInfoDto? Payment, IReadOnlyList<InvoiceLineDto> Lines,
    long PaidAmount, long Remaining, DateOnly? CarriedToPeriod);
