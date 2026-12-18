using SoTro.Domain.Common;
using SoTro.Domain.Enums;

namespace SoTro.Domain.Entities;

/// <summary>Một lần chủ trọ nhắc nợ một hóa đơn. Chỉ thêm, không sửa; thời điểm nhắc là CreatedAt.</summary>
public class ReminderLog : AuditableEntity
{
    /// <summary>Khóa chính.</summary>
    public Guid Id { get; set; }

    /// <summary>Chủ trọ sở hữu.</summary>
    public Guid OwnerId { get; set; }

    /// <summary>Hóa đơn được nhắc.</summary>
    public Guid InvoiceId { get; set; }

    /// <summary>Kênh đã dùng.</summary>
    public ReminderChannel Channel { get; set; }

    /// <summary>Nội dung đã gửi hoặc chép.</summary>
    public string Message { get; set; } = null!;
}
