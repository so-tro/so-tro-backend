using SoTro.Domain.Entities;

namespace SoTro.Application.Interfaces.Repositories;

/// <summary>Số phòng của một nhà.</summary>
public record RoomCount(int Total, int Occupied);

/// <summary>Truy vấn phòng và đợt thuê. Mọi truy vấn chỉ thấy dữ liệu của tài khoản đang đăng nhập.</summary>
public interface IRoomRepository : IRepository<Room>
{
    /// <summary>Phòng của một nhà, kèm đợt thuê đang hoạt động, xếp theo tầng rồi số phòng.</summary>
    Task<List<Room>> ListByPropertyAsync(Guid propertyId, CancellationToken ct);

    /// <summary>Mọi phòng của nhà, kèm các đợt thuê có ngày nằm trong khoảng from đến to.</summary>
    Task<List<Room>> ListWithLeasesBetweenAsync(Guid propertyId, DateOnly from, DateOnly to, CancellationToken ct);

    /// <summary>Số hoặc tên các phòng đã có trong nhà.</summary>
    Task<List<string>> ListCodesAsync(Guid propertyId, CancellationToken ct);

    /// <summary>Số phòng và số phòng đang thuê, theo từng nhà.</summary>
    Task<Dictionary<Guid, RoomCount>> CountByPropertyAsync(CancellationToken ct);

    /// <summary>Phòng đã từng có đợt thuê nào chưa.</summary>
    Task<bool> HasLeaseAsync(Guid roomId, CancellationToken ct);

    /// <summary>Ngày trả phòng gần nhất của phòng, null nếu chưa có.</summary>
    Task<DateOnly?> GetLastEndDateAsync(Guid roomId, CancellationToken ct);

    /// <summary>Đợt thuê đang hoạt động của người thuê, kèm người thuê.</summary>
    Task<Lease?> GetActiveLeaseByTenantAsync(Guid tenantId, CancellationToken ct);

    /// <summary>Thêm đợt thuê, kèm người thuê (chưa lưu).</summary>
    void Add(Lease lease);
}
