namespace SoTro.Domain.Enums;

/// <summary>Nhà cung cấp dịch vụ báo biến động số dư.</summary>
public enum BankFeedProvider
{
    /// <summary>SePay (sepay.vn)</summary>
    SePay,
}

/// <summary>Kết quả đối soát một giao dịch ngân hàng.</summary>
public enum BankTransactionStatus
{
    /// <summary>Đã khớp hóa đơn và ghi thu tiền</summary>
    Matched,
    /// <summary>Chưa khớp, chờ chủ trọ gán hóa đơn</summary>
    Pending,
    /// <summary>Bỏ qua, không phải tiền thu trọ</summary>
    Ignored,
}

/// <summary>Vì sao giao dịch chưa khớp hoặc bị bỏ qua.</summary>
public enum BankTransactionReason
{
    /// <summary>Nội dung không có mã hóa đơn</summary>
    NoCode,
    /// <summary>Nội dung có nhiều mã hóa đơn khác nhau</summary>
    Ambiguous,
    /// <summary>Hóa đơn không thu được: chưa phát hành, đã hủy, đã chuyển nợ hoặc đã trả đủ</summary>
    NotPayable,
    /// <summary>Không phải tiền vào tài khoản</summary>
    Outgoing,
    /// <summary>Chủ trọ tự bỏ qua hoặc gỡ khỏi hóa đơn</summary>
    Manual,
}
