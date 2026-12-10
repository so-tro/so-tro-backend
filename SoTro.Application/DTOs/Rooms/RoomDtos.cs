using System.ComponentModel.DataAnnotations;
using SoTro.Application.DTOs.Invoices;
using SoTro.Application.DTOs.Readings;

namespace SoTro.Application.DTOs.Rooms;

// ---- Dữ liệu vào ----

/// <summary>Thêm hoặc sửa một phòng.</summary>
public class RoomRequest
{
    /// <summary>Số hoặc tên phòng.</summary>
    [Required, MaxLength(20)]
    public string Code { get; set; } = "";

    /// <summary>Tầng.</summary>
    [Range(0, 50)]
    public int Floor { get; set; }

    /// <summary>Giá thuê niêm yết (đồng).</summary>
    [Range(0, 1_000_000_000)]
    public long BaseRent { get; set; }
}

/// <summary>Tạo phòng hàng loạt theo tầng, đặt tên kiểu 101, 102, 201.</summary>
public class BulkRoomRequest
{
    /// <summary>Số tầng.</summary>
    [Range(1, 20)]
    public int Floors { get; set; }

    /// <summary>Số phòng mỗi tầng.</summary>
    [Range(1, 50)]
    public int RoomsPerFloor { get; set; }

    /// <summary>Giá thuê mặc định (đồng).</summary>
    [Range(0, 1_000_000_000)]
    public long BaseRent { get; set; }
}

/// <summary>Thông tin khách và đợt thuê, dùng khi nhận phòng hoặc sửa.</summary>
public class TenancyRequest
{
    /// <summary>Họ và tên người đại diện.</summary>
    [Required, MaxLength(100)]
    public string FullName { get; set; } = "";

    /// <summary>Số điện thoại, cũng là Zalo (tùy chọn).</summary>
    [MaxLength(20), RegularExpression(@"^[0-9+ .]*$")]
    public string? Phone { get; set; }

    /// <summary>Số người ở.</summary>
    [Range(1, 50)]
    public int Occupants { get; set; }

    /// <summary>Ngày vào.</summary>
    [Required]
    public DateOnly? StartDate { get; set; }

    /// <summary>Giá thuê thực tế (đồng).</summary>
    [Range(0, 1_000_000_000)]
    public long RentAmount { get; set; }

    /// <summary>Tiền cọc (đồng).</summary>
    [Range(0, 1_000_000_000)]
    public long DepositAmount { get; set; }
}

/// <summary>Trả phòng và tất toán cọc.</summary>
public class CheckoutRequest
{
    /// <summary>Ngày trả phòng.</summary>
    [Required]
    public DateOnly? EndDate { get; set; }

    /// <summary>Tiền cọc trả lại khách (đồng).</summary>
    [Range(0, 1_000_000_000)]
    public long DepositRefund { get; set; }

    /// <summary>Ghi chú, ví dụ lý do trừ cọc.</summary>
    [MaxLength(500)]
    public string? Note { get; set; }

    /// <summary>Phần cọc trừ vào số khách còn nợ (đồng).</summary>
    [Range(0, 1_000_000_000)]
    public long DepositDeducted { get; set; }

    /// <summary>Trả phòng mà không lập hóa đơn cuối.</summary>
    public bool SkipInvoice { get; set; }

    /// <summary>Số điện nước chốt lúc đi. Server tự gán phòng.</summary>
    public List<ReadingInput> Readings { get; set; } = [];
}

/// <summary>
/// Kết quả (hoặc bản xem trước) của việc trả phòng. Invoice: hóa đơn tháng cuối, null khi không lập.
/// AlreadyIssued: hóa đơn tháng cuối đã phát hành từ trước. Owing: tổng khách còn nợ trước khi trừ cọc.
/// Kept: phần cọc chủ trọ giữ lại.
/// </summary>
public record CheckoutResultDto(
    InvoiceDto? Invoice, bool AlreadyIssued, long Owing, long Deposit, long Deducted, long Refund, long Kept,
    string? Warning);

// ---- Dữ liệu ra ----

/// <summary>Đợt thuê đang hoạt động của phòng.</summary>
public record TenancyDto(
    Guid TenantId, string FullName, string? Phone, int Occupants,
    DateOnly StartDate, long RentAmount, long DepositAmount);

/// <summary>Phòng trả về cho client. Tenancy null là phòng trống.</summary>
public record RoomDto(Guid Id, Guid PropertyId, string Code, int Floor, long BaseRent, TenancyDto? Tenancy);

/// <summary>Kết quả tạo phòng hàng loạt. Phòng đã có sẵn được bỏ qua.</summary>
public record BulkRoomResult(int Created, int Skipped);
