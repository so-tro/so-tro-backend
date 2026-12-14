using Microsoft.EntityFrameworkCore;
using SoTro.Application.DTOs.Admin;
using SoTro.Application.Interfaces.Repositories;
using SoTro.Domain.Entities;
using SoTro.Domain.Enums;
using SoTro.Infrastructure.Data;

namespace SoTro.Infrastructure.Repositories;

/// <summary>Truy vấn cho quản trị. Bỏ bộ lọc theo chủ trọ nên chỉ được gọi từ API của admin.</summary>
public class AdminRepository(AppDbContext db) : IAdminRepository
{
    private IQueryable<User> Owners => db.Users.Where(user => user.Role == UserRole.Owner);

    public async Task<List<(UserStatus Status, DateTimeOffset CreatedAt)>> ListOwnerSummariesAsync(
        CancellationToken ct)
    {
        var rows = await Owners.Select(user => new { user.Status, user.CreatedAt }).ToListAsync(ct);
        return rows.Select(row => (row.Status, row.CreatedAt)).ToList();
    }

    // So khớp không phân biệt hoa thường; email đã lưu sẵn chữ thường.
    public async Task<(List<User> Items, int Total)> SearchOwnersAsync(
        string? search, UserStatus? status, int skip, int take, CancellationToken ct)
    {
        var query = Owners;
        if (status is not null) query = query.Where(user => user.Status == status);
        var term = search?.Trim().ToLower();
        if (!string.IsNullOrEmpty(term))
            query = query.Where(user => user.FullName.ToLower().Contains(term)
                || (user.Email != null && ((string)user.Email).Contains(term))
                || (user.Phone != null && user.Phone.Contains(term)));

        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(user => user.CreatedAt).Skip(skip).Take(take).ToListAsync(ct);
        return (items, total);
    }

    public Task<User?> GetOwnerAsync(Guid id, CancellationToken ct) =>
        Owners.FirstOrDefaultAsync(user => user.Id == id, ct);

    public async Task<Dictionary<Guid, OwnedCounts>> CountOwnedAsync(
        IReadOnlyCollection<Guid> ownerIds, CancellationToken ct)
    {
        var properties = await db.Properties.IgnoreQueryFilters()
            .Where(property => ownerIds.Contains(property.OwnerId))
            .GroupBy(property => property.OwnerId)
            .Select(group => new { group.Key, Count = group.Count() })
            .ToDictionaryAsync(row => row.Key, row => row.Count, ct);
        var rooms = await db.Rooms.IgnoreQueryFilters()
            .Where(room => ownerIds.Contains(room.OwnerId))
            .GroupBy(room => room.OwnerId)
            .Select(group => new { group.Key, Count = group.Count() })
            .ToDictionaryAsync(row => row.Key, row => row.Count, ct);

        return properties.ToDictionary(
            row => row.Key, row => new OwnedCounts(row.Value, rooms.GetValueOrDefault(row.Key)));
    }

    public async Task<OwnedCounts> CountAllAsync(CancellationToken ct) => new(
        await db.Properties.IgnoreQueryFilters().CountAsync(ct),
        await db.Rooms.IgnoreQueryFilters().CountAsync(ct));

    // Tiền cấn từ cọc không phải tiền mới thu nên không cộng.
    public async Task<BillingStatsDto> GetBillingStatsAsync(DateOnly period, Guid? ownerId, CancellationToken ct)
    {
        var invoices = db.Invoices.IgnoreQueryFilters()
            .Where(invoice => invoice.Period == period && invoice.Status == InvoiceStatus.Issued);
        var payments = db.Payments.IgnoreQueryFilters()
            .Where(payment => payment.VoidedAt == null && payment.Method != PaymentMethod.Deposit
                && payment.PaidOn >= period && payment.PaidOn < period.AddMonths(1));
        if (ownerId is not null)
        {
            invoices = invoices.Where(invoice => invoice.OwnerId == ownerId);
            payments = payments.Where(payment => payment.OwnerId == ownerId);
        }

        var issued = await invoices.CountAsync(ct);
        var paid = await invoices.CountAsync(invoice => db.Payments.IgnoreQueryFilters()
            .Where(payment => payment.InvoiceId == invoice.Id && payment.VoidedAt == null)
            .Sum(payment => payment.Amount) >= invoice.Total, ct);
        var collected = await payments.SumAsync(payment => payment.Amount, ct);
        return new BillingStatsDto(issued, paid, collected);
    }

    // Phòng đang thuê là phòng có hợp đồng chưa kết thúc.
    public async Task<List<AdminPropertyDto>> ListPropertiesAsync(Guid ownerId, CancellationToken ct)
    {
        var properties = await db.Properties.IgnoreQueryFilters()
            .Where(property => property.OwnerId == ownerId)
            .OrderBy(property => property.Name)
            .ToListAsync(ct);
        var rooms = await db.Rooms.IgnoreQueryFilters()
            .Where(room => room.OwnerId == ownerId)
            .Select(room => new
            {
                room.PropertyId,
                Occupied = db.Leases.IgnoreQueryFilters()
                    .Any(lease => lease.RoomId == room.Id && lease.EndDate == null),
            })
            .ToListAsync(ct);

        return properties.Select(property => new AdminPropertyDto(
            property.Id, property.Name,
            string.Join(", ", new[] { property.AddressLine, property.Ward, property.Province }),
            rooms.Count(room => room.PropertyId == property.Id),
            rooms.Count(room => room.PropertyId == property.Id && room.Occupied))).ToList();
    }

    public async Task<(List<LoginEvent> Items, int Total)> ListLoginsAsync(
        Guid userId, int skip, int take, CancellationToken ct)
    {
        var query = db.LoginEvents.Where(item => item.UserId == userId);
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(item => item.CreatedAt).Skip(skip).Take(take).ToListAsync(ct);
        return (items, total);
    }

    public async Task<(List<AuditLog> Items, int Total)> ListLogsAsync(int skip, int take, CancellationToken ct)
    {
        var total = await db.AuditLogs.CountAsync(ct);
        var items = await db.AuditLogs
            .Include(log => log.Admin)
            .Include(log => log.TargetUser)
            .OrderByDescending(log => log.CreatedAt)
            .Skip(skip).Take(take)
            .ToListAsync(ct);
        return (items, total);
    }

    public void AddLog(AuditLog log) => db.AuditLogs.Add(log);
}
