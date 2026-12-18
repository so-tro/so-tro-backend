using Microsoft.EntityFrameworkCore;
using SoTro.Application.Interfaces.Repositories;
using SoTro.Domain.Entities;
using SoTro.Infrastructure.Data;

namespace SoTro.Infrastructure.Repositories;

/// <summary>Truy vấn lịch sử nhắc nợ. Việc lọc theo chủ trọ do query filter đảm nhận.</summary>
public class ReminderRepository(AppDbContext db) : IReminderRepository
{
    public Task<List<ReminderLog>> ListByInvoicesAsync(IReadOnlyCollection<Guid> invoiceIds, CancellationToken ct) =>
        db.ReminderLogs.Where(log => invoiceIds.Contains(log.InvoiceId)).OrderByDescending(log => log.CreatedAt).ToListAsync(ct);

    public async Task<Dictionary<Guid, string>> ListPhonesAsync(IReadOnlyCollection<Guid> leaseIds, CancellationToken ct)
    {
        var rows = await db.Leases.Where(lease => leaseIds.Contains(lease.Id) && lease.Tenant.Phone != null)
            .Select(lease => new { lease.Id, Phone = lease.Tenant.Phone! }).ToListAsync(ct);
        return rows.ToDictionary(row => row.Id, row => row.Phone);
    }

    public void Add(ReminderLog log) => db.ReminderLogs.Add(log);
}
