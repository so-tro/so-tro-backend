namespace SoTro.Domain.Enums;

/// <summary>Trạng thái hóa đơn.</summary>
public enum InvoiceStatus
{
    /// <summary>Nháp, còn sửa được</summary>
    Draft,
    /// <summary>Đã phát hành, bị khóa</summary>
    Issued,
    /// <summary>Đã hủy, giữ làm lịch sử</summary>
    Void,
}

/// <summary>Loại dòng tiền.</summary>
public enum BillLineKind
{
    /// <summary>Tiền phòng</summary>
    Rent,
    /// <summary>Tiền điện và VAT điện</summary>
    Electricity,
    /// <summary>Tiền nước</summary>
    Water,
    /// <summary>Phí dịch vụ</summary>
    Service,
    /// <summary>Khoản thêm tay, âm là giảm trừ</summary>
    Adjustment,
    /// <summary>Nợ hoặc tiền trả dư chuyển từ kỳ trước</summary>
    CarryOver,
}

/// <summary>Hình thức trả tiền.</summary>
public enum PaymentMethod
{
    /// <summary>Tiền mặt</summary>
    Cash,
    /// <summary>Chuyển khoản</summary>
    BankTransfer,
    /// <summary>Trừ vào tiền cọc khi trả phòng</summary>
    Deposit,
}
