using SoTro.Domain.Entities;
using SoTro.Domain.Enums;

namespace SoTro.Domain.Billing;

/// <summary>Tiền phát sinh của một hóa đơn và phần đã thu được cho nó.</summary>
public record Collection(Invoice Invoice, long Charge, long Collected);

/// <summary>Chia tiền đã thu về đúng kỳ phát sinh, để báo cáo từng tháng.</summary>
public static class Collections
{
    /// <summary>
    /// Mọi tiền của một đợt thuê trừ vào kỳ cũ trước, dù được ghi trên hóa đơn nào. Nhờ vậy nợ đã
    /// chuyển sang kỳ sau không bị tính hai lần, và tổng còn thiếu các kỳ bằng tổng công nợ.
    /// </summary>
    public static List<Collection> Allocate(IEnumerable<Invoice> issued) => issued
        .GroupBy(invoice => invoice.LeaseId ?? invoice.Id)
        .SelectMany(group =>
        {
            var money = group.Sum(invoice => invoice.PaidAmount);
            return group.OrderBy(invoice => invoice.Period).Select(invoice =>
            {
                var charge = invoice.Total
                    - invoice.Lines.Where(line => line.Kind == BillLineKind.CarryOver).Sum(line => line.Amount);
                var collected = Math.Min(money, charge);
                money -= collected;
                return new Collection(invoice, charge, collected);
            }).ToList();
        })
        .ToList();
}
