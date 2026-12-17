using System.Globalization;
using System.Text;
using SoTro.Application.Interfaces.Repositories;
using SoTro.Domain.Entities;
using SoTro.Domain.Enums;

namespace SoTro.Application.Services;

/// <summary>Khớp giao dịch ngân hàng với hóa đơn và ghi thu tiền. Không lưu, người gọi tự lưu.</summary>
public class BankReconciler(IInvoiceRepository invoices, TimeProvider clock)
{
    // Giờ Việt Nam là UTC+7.
    private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);

    // Mã hóa đơn: "NT" + MMyy + "P" + số phòng (1-6 ký tự) + 4 ký tự ngẫu nhiên, nên dài 12-17 ký tự.
    private const int MinCodeLength = 12;
    private const int MaxCodeLength = 17;

    // ---- Khớp ----

    /// <summary>Tìm hóa đơn theo nội dung chuyển khoản. Khớp được và thu được thì ghi thu tiền, không thì để chờ.</summary>
    public async Task MatchAsync(BankTransaction transaction, CancellationToken ct)
    {
        var candidates = FindCodeCandidates(transaction.Content);
        var found = candidates.Count == 0 ? [] : await invoices.ListByCodesAsync(candidates, ct);

        // Mã ngắn nằm trong mã dài hơn là cùng một mã, không tính là hai.
        var distinct = found
            .Where(invoice => !found.Any(other => other.Code!.Length > invoice.Code!.Length
                && other.Code.Contains(invoice.Code, StringComparison.Ordinal)))
            .ToList();

        if (distinct.Count == 0) Hold(transaction, BankTransactionReason.NoCode);
        else if (distinct.Count > 1) Hold(transaction, BankTransactionReason.Ambiguous);
        else if (!IsPayable(distinct[0]) || distinct[0].Remaining <= 0) Hold(transaction, BankTransactionReason.NotPayable);
        else Settle(transaction, distinct[0]);
    }

    /// <summary>Ghi thu tiền cho hóa đơn đúng số tiền nhận được: thiếu thì thu một phần, thừa thì thành trả dư.</summary>
    public void Settle(BankTransaction transaction, Invoice invoice)
    {
        transaction.Status = BankTransactionStatus.Matched;
        transaction.Reason = null;
        transaction.InvoiceId = invoice.Id;

        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime.AddHours(7));
        var paidOn = DateOnly.FromDateTime(transaction.TransferredAt.ToOffset(VietnamOffset).DateTime);
        var note = "Chuyển khoản tự động: " + transaction.Content;

        invoices.AddPayment(new Payment
        {
            OwnerId = invoice.OwnerId,
            InvoiceId = invoice.Id,
            Amount = transaction.Amount,
            Method = PaymentMethod.BankTransfer,
            PaidOn = paidOn > today ? today : paidOn,
            Note = note.Length > 200 ? note[..200] : note,
            BankTransactionId = transaction.Id,
        });
    }

    /// <summary>Hóa đơn còn thu được tiền không: đã phát hành và chưa chuyển nợ sang kỳ sau.</summary>
    public static bool IsPayable(Invoice invoice) =>
        invoice.Status == InvoiceStatus.Issued && invoice.CarriedToInvoiceId is null;

    // Để chờ chủ trọ xử lý.
    private static void Hold(BankTransaction transaction, BankTransactionReason reason)
    {
        transaction.Status = BankTransactionStatus.Pending;
        transaction.Reason = reason;
        transaction.InvoiceId = null;
    }

    // ---- Đọc mã trong nội dung ----

    /// <summary>
    /// Các chuỗi trong nội dung có dạng mã hóa đơn. Ngân hàng hay bỏ dấu, chèn hoặc bỏ khoảng trắng,
    /// đổi hoa thường, nên so sánh sau khi chuẩn hóa.
    /// </summary>
    public static IReadOnlyList<string> FindCodeCandidates(string content)
    {
        var text = Normalize(content);
        var result = new HashSet<string>(StringComparer.Ordinal);

        for (var start = 0; start + MinCodeLength <= text.Length; start++)
        {
            if (text[start] != 'N' || text[start + 1] != 'T' || text[start + 6] != 'P') continue;
            if (text.AsSpan(start + 2, 4).ContainsAnyExceptInRange('0', '9')) continue;

            for (var length = MinCodeLength; length <= MaxCodeLength && start + length <= text.Length; length++)
                result.Add(text.Substring(start, length));
        }
        return [.. result];
    }

    /// <summary>Bỏ dấu, chuyển hoa và chỉ giữ chữ, số.</summary>
    public static string Normalize(string text)
    {
        var builder = new StringBuilder(text.Length);
        foreach (var raw in text.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(raw) == UnicodeCategory.NonSpacingMark) continue;
            var c = raw is 'đ' or 'Đ' ? 'D' : char.ToUpperInvariant(raw);
            if (c is (>= 'A' and <= 'Z') or (>= '0' and <= '9')) builder.Append(c);
        }
        return builder.ToString();
    }
}
