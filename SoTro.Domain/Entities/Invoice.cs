using SoTro.Domain.Common;
using SoTro.Domain.Enums;

namespace SoTro.Domain.Entities;

/// <summary>
/// Hóa đơn một phòng trong một kỳ. Tên nhà, tên khách, tài khoản và các dòng tiền được chụp lại,
/// để sửa dữ liệu sau này không làm đổi hóa đơn đã phát hành.
/// </summary>
public class Invoice : AuditableEntity
{
    /// <summary>Khóa chính.</summary>
    public Guid Id { get; set; }

    /// <summary>Chủ trọ sở hữu.</summary>
    public Guid OwnerId { get; set; }

    /// <summary>Nhà trọ.</summary>
    public Guid PropertyId { get; set; }

    /// <summary>Phòng.</summary>
    public Guid RoomId { get; set; }

    /// <summary>Đợt thuê chịu hóa đơn này. Nợ đi theo đợt thuê, không theo phòng.</summary>
    public Guid? LeaseId { get; set; }

    /// <summary>Ngày 1 của tháng tính tiền.</summary>
    public DateOnly Period { get; set; }

    /// <summary>Trạng thái.</summary>
    public InvoiceStatus Status { get; set; }

    /// <summary>Số phòng lúc lập.</summary>
    public string RoomCode { get; set; } = null!;

    /// <summary>Tên khách lúc lập.</summary>
    public string TenantName { get; set; } = null!;

    /// <summary>Làm tròn tổng đến 1.000đ.</summary>
    public bool RoundToThousand { get; set; }

    /// <summary>Tổng phải trả (đồng).</summary>
    public long Total { get; set; }

    // ---- Chỉ có sau khi phát hành ----

    /// <summary>Mã hóa đơn, cũng là nội dung chuyển khoản. Không trùng trong toàn hệ thống.</summary>
    public string? Code { get; set; }

    /// <summary>Mã ngẫu nhiên trong link khách xem.</summary>
    public string? PublicToken { get; set; }

    /// <summary>Lúc phát hành.</summary>
    public DateTimeOffset? IssuedAt { get; set; }

    /// <summary>Hạn thanh toán.</summary>
    public DateOnly? DueDate { get; set; }

    /// <summary>Tên nhà lúc phát hành.</summary>
    public string? PropertyName { get; set; }

    /// <summary>Mã BIN ngân hàng nhận tiền. Null là nhà chưa chọn tài khoản.</summary>
    public string? BankBin { get; set; }

    /// <summary>Tên ngân hàng.</summary>
    public string? BankName { get; set; }

    /// <summary>Số tài khoản.</summary>
    public string? AccountNumber { get; set; }

    /// <summary>Tên chủ tài khoản.</summary>
    public string? AccountName { get; set; }

    /// <summary>Lý do hủy.</summary>
    public string? VoidReason { get; set; }

    /// <summary>Hóa đơn đã nhận số còn lại của hóa đơn này. Khác null thì không thu ở đây nữa.</summary>
    public Guid? CarriedToInvoiceId { get; set; }

    /// <summary>Các lần thu, gồm cả lần đã hủy.</summary>
    public ICollection<Payment> Payments { get; set; } = [];

    /// <summary>Số đã thu.</summary>
    public long PaidAmount => Payments.Where(payment => payment.VoidedAt == null).Sum(payment => payment.Amount);

    /// <summary>Số còn phải trả, âm là khách đang trả dư.</summary>
    public long Remaining => Total - PaidAmount;

    /// <summary>Các dòng tiền.</summary>
    public ICollection<InvoiceLine> Lines { get; set; } = [];

    /// <summary>Tiền phát sinh của riêng kỳ này, không gồm phần chuyển từ kỳ trước.</summary>
    public long Charges => Lines.Where(line => line.Kind != BillLineKind.CarryOver).Sum(line => line.Amount);

    /// <summary>Tính lại tổng từ các dòng. Chỉ làm tròn tiền kỳ này, nợ cũ giữ đúng từng đồng.</summary>
    public void UpdateTotal()
    {
        var charges = RoundToThousand
            ? (long)Math.Round(Charges / 1000m, 0, MidpointRounding.AwayFromZero) * 1000
            : Charges;
        Total = charges + Lines.Where(line => line.Kind == BillLineKind.CarryOver).Sum(line => line.Amount);
    }
}

/// <summary>Một dòng tiền đã chụp lại trên hóa đơn.</summary>
public class InvoiceLine
{
    /// <summary>Khóa chính.</summary>
    public Guid Id { get; set; }

    /// <summary>Chủ trọ sở hữu.</summary>
    public Guid OwnerId { get; set; }

    /// <summary>Hóa đơn chứa dòng này.</summary>
    public Guid InvoiceId { get; set; }

    /// <summary>Thứ tự hiển thị.</summary>
    public int LineNo { get; set; }

    /// <summary>Loại dòng.</summary>
    public BillLineKind Kind { get; set; }

    /// <summary>Tên khoản.</summary>
    public string Name { get; set; } = null!;

    /// <summary>Số lượng.</summary>
    public decimal Quantity { get; set; }

    /// <summary>Đơn vị.</summary>
    public string Unit { get; set; } = "";

    /// <summary>Đơn giá, null khi không có một đơn giá chung.</summary>
    public long? UnitPrice { get; set; }

    /// <summary>Thành tiền, âm là giảm trừ.</summary>
    public long Amount { get; set; }

    /// <summary>Ghi chú, ví dụ số cũ và số mới của đồng hồ.</summary>
    public string? Note { get; set; }
}
