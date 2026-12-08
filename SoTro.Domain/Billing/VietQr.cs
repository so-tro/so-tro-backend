namespace SoTro.Domain.Billing;

/// <summary>Ghép link ảnh QR chuyển khoản của dịch vụ vietqr.io.</summary>
public static class VietQr
{
    /// <summary>Link trả về ảnh QR có sẵn số tiền, nội dung và tên người nhận.</summary>
    public static string ImageUrl(
        string bankBin, string accountNumber, long amount, string content, string accountName) =>
        $"https://img.vietqr.io/image/{Uri.EscapeDataString(bankBin)}-{Uri.EscapeDataString(accountNumber)}-compact2.png"
        + $"?amount={amount}&addInfo={Uri.EscapeDataString(content)}&accountName={Uri.EscapeDataString(accountName)}";
}
