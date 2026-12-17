using Microsoft.EntityFrameworkCore;
using SoTro.Application.Interfaces.Repositories;
using SoTro.Domain.Entities;
using SoTro.Domain.Enums;
using SoTro.Infrastructure.Data;

namespace SoTro.Infrastructure.Repositories;

/// <summary>Truy vấn hóa đơn. Việc lọc theo chủ trọ do query filter đảm nhận, trừ nơi ghi chú.</summary>
public class InvoiceRepository(AppDbContext db) : IInvoiceRepository
{
    // ---- Đọc ----

    private IQueryable<Invoice> WithLines =>
        db.Invoices.Include(invoice => invoice.Lines).Include(invoice => invoice.Payments);

    public Task<List<Invoice>> ListIssuedInvoicesAsync(Guid propertyId, CancellationToken ct) =>
        WithLines.Where(invoice => invoice.PropertyId == propertyId && invoice.Status == InvoiceStatus.Issued)
            .ToListAsync(ct);

    public Task<DateOnly?> GetPeriodAsync(Guid id, CancellationToken ct) =>
        db.Invoices.IgnoreQueryFilters().Where(invoice => invoice.Id == id)
            .Select(invoice => (DateOnly?)invoice.Period)
            .FirstOrDefaultAsync(ct);

    public void AddPayment(Payment payment) => db.Payments.Add(payment);

    public Task<List<Invoice>> ListAsync(Guid propertyId, DateOnly period, CancellationToken ct) =>
        WithLines.Where(invoice => invoice.PropertyId == propertyId && invoice.Period == period).ToListAsync(ct);

    public Task<Invoice?> GetByIdAsync(Guid id, CancellationToken ct) =>
        WithLines.FirstOrDefaultAsync(invoice => invoice.Id == id, ct);

    // Bỏ filter theo chủ trọ: token ngẫu nhiên 128 bit chính là quyền xem.
    public Task<Invoice?> GetByTokenAsync(string token, CancellationToken ct) =>
        WithLines.IgnoreQueryFilters().AsNoTracking()
            .FirstOrDefaultAsync(invoice => invoice.PublicToken == token, ct);

    public async Task<HashSet<(Guid RoomId, DateOnly Period)>> ListIssuedAsync(Guid propertyId, CancellationToken ct)
    {
        var list = await db.Invoices
            .Where(invoice => invoice.PropertyId == propertyId && invoice.Status == InvoiceStatus.Issued)
            .Select(invoice => new { invoice.RoomId, invoice.Period })
            .ToListAsync(ct);
        return list.Select(item => (item.RoomId, item.Period)).ToHashSet();
    }

    // Bỏ filter vì mã phải duy nhất toàn hệ thống.
    public Task<bool> CodeExistsAsync(string code, CancellationToken ct) =>
        db.Invoices.IgnoreQueryFilters().AnyAsync(invoice => invoice.Code == code, ct);

    public Task<List<Invoice>> ListByCodesAsync(IReadOnlyCollection<string> codes, CancellationToken ct) =>
        db.Invoices.Include(invoice => invoice.Payments)
            .Where(invoice => invoice.Code != null && codes.Contains(invoice.Code)).ToListAsync(ct);

    public Task<List<Invoice>> ListByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct) =>
        db.Invoices.Include(invoice => invoice.Payments).Where(invoice => ids.Contains(invoice.Id)).ToListAsync(ct);

    public Task<List<Invoice>> ListOpenAsync(DateOnly sincePeriod, CancellationToken ct) =>
        db.Invoices.Include(invoice => invoice.Payments)
            .Where(invoice => invoice.Status == InvoiceStatus.Issued && invoice.CarriedToInvoiceId == null
                && invoice.Period >= sincePeriod)
            .ToListAsync(ct);

    // ---- Ghi ----

    public void Add(Invoice invoice) => db.Invoices.Add(invoice);

    // EF tự đưa dòng mới vào Lines của hóa đơn đang theo dõi.
    public void AddLine(InvoiceLine line) => db.InvoiceLines.Add(line);

    public void RemoveLine(Invoice invoice, InvoiceLine line)
    {
        invoice.Lines.Remove(line);
        db.InvoiceLines.Remove(line);
    }

    // Khóa ngoại không xóa dây chuyền nên phải xóa dòng trước.
    public void Remove(Invoice invoice)
    {
        db.InvoiceLines.RemoveRange(invoice.Lines);
        db.Invoices.Remove(invoice);
    }
}
