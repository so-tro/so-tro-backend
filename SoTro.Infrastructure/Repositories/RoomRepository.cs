using Microsoft.EntityFrameworkCore;
using SoTro.Application.Interfaces.Repositories;
using SoTro.Domain.Entities;
using SoTro.Infrastructure.Data;

namespace SoTro.Infrastructure.Repositories;

/// <summary>Truy vấn phòng và đợt thuê. Việc lọc theo chủ trọ do query filter trong AppDbContext đảm nhận.</summary>
public class RoomRepository(AppDbContext db) : BaseRepository<Room>(db), IRoomRepository
{
    /// <summary>Phòng luôn kèm đợt thuê đang hoạt động và người thuê.</summary>
    protected override IQueryable<Room> Query =>
        Db.Rooms.Include(room => room.Leases.Where(lease => lease.EndDate == null))
            .ThenInclude(lease => lease.Tenant);

    // ---- Đọc ----

    // Phòng của một nhà, xếp theo tầng rồi số phòng.
    public async Task<List<Room>> ListByPropertyAsync(Guid propertyId, CancellationToken ct)
    {
        var list = await Query.AsNoTracking()
            .Where(room => room.PropertyId == propertyId)
            .ToListAsync(ct);
        return Sort(list);
    }

    // Không dùng Query vì cần cả đợt thuê đã kết thúc.
    public async Task<List<Room>> ListWithLeasesBetweenAsync(
        Guid propertyId, DateOnly from, DateOnly to, CancellationToken ct)
    {
        var list = await Db.Rooms.AsNoTracking()
            .Include(room => room.Leases.Where(
                lease => lease.StartDate <= to && (lease.EndDate == null || lease.EndDate >= from)))
            .ThenInclude(lease => lease.Tenant)
            .Where(room => room.PropertyId == propertyId)
            .ToListAsync(ct);
        return Sort(list);
    }

    // Xếp theo tầng, rồi theo độ dài số phòng trước để "2" đứng trước "10".
    private static List<Room> Sort(List<Room> list) =>
        list.OrderBy(room => room.Floor).ThenBy(room => room.Code.Length).ThenBy(room => room.Code).ToList();

    public Task<List<string>> ListCodesAsync(Guid propertyId, CancellationToken ct) =>
        Db.Rooms.Where(room => room.PropertyId == propertyId).Select(room => room.Code).ToListAsync(ct);

    // Đếm trong database, không tải từng phòng.
    public Task<Dictionary<Guid, RoomCount>> CountByPropertyAsync(CancellationToken ct) =>
        Db.Rooms
            .Select(room => new { room.PropertyId, Occupied = room.Leases.Any(lease => lease.EndDate == null) })
            .GroupBy(room => room.PropertyId)
            .Select(group => new { group.Key, Total = group.Count(), Occupied = group.Sum(r => r.Occupied ? 1 : 0) })
            .ToDictionaryAsync(row => row.Key, row => new RoomCount(row.Total, row.Occupied), ct);

    // Tính cả đợt thuê đã kết thúc.
    public Task<bool> HasLeaseAsync(Guid roomId, CancellationToken ct) =>
        Db.Leases.AnyAsync(lease => lease.RoomId == roomId, ct);

    // Null nếu phòng chưa có khách nào trả.
    public Task<DateOnly?> GetLastEndDateAsync(Guid roomId, CancellationToken ct) =>
        Db.Leases.Where(lease => lease.RoomId == roomId).MaxAsync(lease => lease.EndDate, ct);

    // Kèm người thuê để sửa.
    public Task<Lease?> GetActiveLeaseByTenantAsync(Guid tenantId, CancellationToken ct) =>
        Db.Leases.Include(lease => lease.Tenant)
            .FirstOrDefaultAsync(lease => lease.TenantId == tenantId && lease.EndDate == null, ct);

    // ---- Ghi ----

    // Người thuê gắn kèm đợt thuê cũng được thêm theo.
    public void Add(Lease lease) => Db.Leases.Add(lease);
}
