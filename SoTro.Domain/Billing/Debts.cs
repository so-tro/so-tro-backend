using System.Globalization;
using SoTro.Domain.Entities;
using SoTro.Domain.Enums;

namespace SoTro.Domain.Billing;

/// <summary>Quy tắc chuyển nợ giữa các kỳ.</summary>
public static class Debts
{
    /// <summary>
    /// Hóa đơn cũ có số còn lại sẽ dồn vào hóa đơn mới: cùng đợt thuê, kỳ trước đó, chưa chuyển đi đâu.
    /// </summary>
    public static List<Invoice> Sources(IEnumerable<Invoice> issued, Guid? leaseId, DateOnly period) => issued
        .Where(item => leaseId != null && item.LeaseId == leaseId && item.Period < period
            && item.Status == InvoiceStatus.Issued && item.CarriedToInvoiceId == null && item.Remaining != 0)
        .OrderBy(item => item.Period)
        .ToList();

    /// <summary>Dòng nợ cũ (hoặc tiền trả dư) của hóa đơn mới, null khi không có gì để chuyển.</summary>
    public static InvoiceLine? CarryLine(IReadOnlyList<Invoice> sources)
    {
        if (sources.Count == 0) return null;
        var amount = sources.Sum(item => item.Remaining);
        return new InvoiceLine
        {
            Kind = BillLineKind.CarryOver,
            Name = amount < 0 ? "Tiền trả dư kỳ trước" : "Nợ kỳ trước",
            Quantity = 1,
            Unit = "lần",
            Amount = amount,
            Note = sources.Count == 1
                ? $"Kỳ {Month(sources[0].Period)}"
                : $"Từ kỳ {Month(sources[0].Period)} đến {Month(sources[^1].Period)}",
        };
    }

    /// <summary>
    /// Hạn của phần nợ lâu nhất trong một hóa đơn. Tiền thu được trừ vào nợ cũ trước,
    /// nên chỉ khi chưa trả hết nợ cũ mới tính theo hạn của kỳ cũ.
    /// </summary>
    public static DateOnly OldestDue(Invoice invoice, IReadOnlyCollection<Invoice> issued)
    {
        var carried = invoice.Lines.Where(line => line.Kind == BillLineKind.CarryOver).Sum(line => line.Amount);
        var older = carried > invoice.PaidAmount
            ? issued.Where(item => item.CarriedToInvoiceId == invoice.Id && item.Remaining > 0)
                .Select(item => OldestDue(item, issued))
                .ToList()
            : [];
        return older.Count > 0 ? older.Min() : invoice.DueDate!.Value;
    }

    private static string Month(DateOnly period) => period.ToString("MM/yyyy", CultureInfo.InvariantCulture);
}
