using SoTro.Domain.Common;
using SoTro.Domain.Enums;

namespace SoTro.Domain.Entities;

/// <summary>Một lần thu tiền của hóa đơn. Không sửa, không xóa; ghi sai thì hủy và ghi lại.</summary>
public class Payment : AuditableEntity
{
    /// <summary>Khóa chính.</summary>
    public Guid Id { get; set; }

    /// <summary>Chủ trọ sở hữu.</summary>
    public Guid OwnerId { get; set; }

    /// <summary>Hóa đơn được trả.</summary>
    public Guid InvoiceId { get; set; }

    /// <summary>Số tiền đã nhận (đồng), luôn dương.</summary>
    public long Amount { get; set; }

    /// <summary>Hình thức trả.</summary>
    public PaymentMethod Method { get; set; }

    /// <summary>Ngày khách trả.</summary>
    public DateOnly PaidOn { get; set; }

    /// <summary>Giao dịch ngân hàng sinh ra lần thu này. Null là chủ trọ tự ghi.</summary>
    public Guid? BankTransactionId { get; set; }

    /// <summary>Ghi chú.</summary>
    public string? Note { get; set; }

    /// <summary>Lúc hủy. Khác null thì không tính vào số đã thu.</summary>
    public DateTimeOffset? VoidedAt { get; set; }

    /// <summary>Lý do hủy.</summary>
    public string? VoidReason { get; set; }
}
