using SoTro.Application.DTOs.Rooms;
using SoTro.Application.Interfaces.Repositories;
using SoTro.Application.Interfaces.Services;
using SoTro.Domain.Entities;
using SoTro.Domain.Exceptions;

namespace SoTro.Application.Services;

/// <summary>Quản lý phòng và khách thuê.</summary>
public class RoomService(
    IRoomRepository rooms,
    IPropertyRepository properties,
    IUnitOfWork unitOfWork)
    : CrudService<Room, RoomRequest, RoomDto>(rooms, unitOfWork), IRoomService
{
    // ---- Phòng ----

    // Kiểm tra nhà trước, để nhà của người khác trả 404 thay vì danh sách rỗng.
    public async Task<IReadOnlyList<RoomDto>> ListAsync(Guid propertyId, CancellationToken ct)
    {
        await FindPropertyAsync(propertyId, ct);
        return (await rooms.ListByPropertyAsync(propertyId, ct)).Select(ToDto).ToList();
    }

    // Thêm một phòng vào nhà.
    public async Task<RoomDto> CreateAsync(Guid propertyId, RoomRequest request, CancellationToken ct)
    {
        var property = await FindPropertyAsync(propertyId, ct);
        return await CreateAsync(NewRoom(property), request, ct);
    }

    // Tạo phòng theo tầng, bỏ qua phòng đã có.
    public async Task<BulkRoomResult> CreateBulkAsync(
        Guid propertyId, BulkRoomRequest request, CancellationToken ct)
    {
        var property = await FindPropertyAsync(propertyId, ct);
        var existing = (await rooms.ListCodesAsync(propertyId, ct)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var created = 0;

        // Phòng thứ n của tầng f có số f*100 + n. Phòng đã có thì bỏ qua để chạy lại không tạo trùng.
        for (var floor = 1; floor <= request.Floors; floor++)
        {
            for (var number = 1; number <= request.RoomsPerFloor; number++)
            {
                var code = (floor * 100 + number).ToString();
                if (existing.Contains(code)) continue;
                var room = NewRoom(property);
                room.Code = code;
                room.Floor = floor;
                room.BaseRent = request.BaseRent;
                rooms.Add(room);
                created++;
            }
        }

        await UnitOfWork.SaveChangesAsync(ct);
        return new BulkRoomResult(created, request.Floors * request.RoomsPerFloor - created);
    }

    // ---- Phần riêng của CRUD ----

    // Dùng khi không thấy phòng, kể cả phòng của người khác.
    protected override AppException NotFound() => new(ErrorKind.NotFound, "room_not_found", "Không tìm thấy phòng.");

    // Số phòng không trùng trong cùng một nhà.
    protected override async Task ApplyAsync(Room room, RoomRequest request, CancellationToken ct)
    {
        var code = request.Code.Trim();
        await EnsureCodeFreeAsync(room.PropertyId, code, room.Code, ct);

        room.Code = code;
        room.Floor = request.Floor;
        room.BaseRent = request.BaseRent;
    }

    // Đổi phòng sang DTO, kèm khách đang thuê.
    protected override Task<IReadOnlyList<RoomDto>> ToDtosAsync(IReadOnlyList<Room> entities, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<RoomDto>>(entities.Select(ToDto).ToList());

    // Chặn xóa phòng đã từng cho thuê.
    protected override async Task EnsureCanDeleteAsync(Room room, CancellationToken ct)
    {
        // Giữ lịch sử thuê: phòng đã từng có khách thì không xóa.
        if (await rooms.HasLeaseAsync(room.Id, ct))
            throw new AppException(ErrorKind.Conflict, "room_has_history",
                "Phòng đã từng cho thuê nên không xóa được.");
    }

    // ---- Khách thuê ----

    // Tạo người thuê và đợt thuê mới cho phòng trống.
    public async Task<RoomDto> MoveInAsync(Guid roomId, TenancyRequest request, CancellationToken ct)
    {
        var room = await FindAsync(roomId, ct);
        if (ActiveLease(room) is not null)
            throw new AppException(ErrorKind.Conflict, "room_occupied", "Phòng đang có người thuê.");
        await EnsureAfterLastTenantAsync(roomId, request, ct);

        var tenant = new Tenant { Id = Guid.NewGuid(), OwnerId = room.OwnerId };
        var lease = new Lease
        {
            Id = Guid.NewGuid(),
            OwnerId = room.OwnerId,
            RoomId = room.Id,
            TenantId = tenant.Id,
            Tenant = tenant,
        };
        Apply(lease, request);
        rooms.Add(lease);
        await UnitOfWork.SaveChangesAsync(ct);
        return ToDto(await FindAsync(roomId, ct));
    }

    // Sửa người thuê và đợt thuê đang hoạt động.
    public async Task<RoomDto> UpdateTenancyAsync(Guid tenantId, TenancyRequest request, CancellationToken ct)
    {
        var lease = await FindActiveLeaseAsync(tenantId, ct);
        await EnsureAfterLastTenantAsync(lease.RoomId, request, ct);

        Apply(lease, request);
        await UnitOfWork.SaveChangesAsync(ct);
        return ToDto(await FindAsync(lease.RoomId, ct));
    }

    // Kết thúc đợt thuê và ghi lại tiền cọc đã trả.
    public async Task CheckoutAsync(Guid tenantId, CheckoutRequest request, CancellationToken ct)
    {
        var lease = await FindActiveLeaseAsync(tenantId, ct);
        if (request.EndDate < lease.StartDate)
            throw Invalid("end_date_before_start", "Ngày trả phòng không được trước ngày vào.");
        if (request.DepositRefund + request.DepositDeducted > lease.DepositAmount)
            throw Invalid("refund_exceeds_deposit", "Tiền trừ và trả lại không được lớn hơn tiền cọc.");

        lease.EndDate = request.EndDate;
        lease.DepositRefund = request.DepositRefund;
        lease.CheckoutNote = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        await UnitOfWork.SaveChangesAsync(ct);
    }

    // ---- Hỗ trợ ----

    private async Task<Property> FindPropertyAsync(Guid id, CancellationToken ct) =>
        await properties.GetByIdAsync(id, ct)
            ?? throw new AppException(ErrorKind.NotFound, "property_not_found", "Không tìm thấy nhà trọ.");

    private async Task<Lease> FindActiveLeaseAsync(Guid tenantId, CancellationToken ct) =>
        await rooms.GetActiveLeaseByTenantAsync(tenantId, ct)
            ?? throw new AppException(ErrorKind.NotFound, "tenancy_not_found", "Không tìm thấy khách đang thuê.");

    private async Task EnsureCodeFreeAsync(Guid propertyId, string code, string? current, CancellationToken ct)
    {
        if (string.Equals(code, current, StringComparison.OrdinalIgnoreCase)) return;
        var codes = await rooms.ListCodesAsync(propertyId, ct);
        if (codes.Contains(code, StringComparer.OrdinalIgnoreCase))
            throw new AppException(ErrorKind.Conflict, "room_code_taken", "Nhà này đã có phòng tên đó.");
    }

    // Hai đợt thuê của một phòng không được chồng ngày lên nhau.
    private async Task EnsureAfterLastTenantAsync(Guid roomId, TenancyRequest request, CancellationToken ct)
    {
        var lastEnd = await rooms.GetLastEndDateAsync(roomId, ct);
        if (request.StartDate < lastEnd)
            throw Invalid("start_date_overlap",
                $"Ngày vào phải từ ngày khách trước trả phòng ({lastEnd:dd/MM/yyyy}).");
    }

    // Phòng mới thuộc về chủ của nhà trọ.
    private static Room NewRoom(Property property) => new()
    {
        Id = Guid.NewGuid(),
        OwnerId = property.OwnerId,
        PropertyId = property.Id,
    };

    private static void Apply(Lease lease, TenancyRequest request)
    {
        lease.Tenant.FullName = request.FullName.Trim();
        lease.Tenant.Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim();
        lease.Occupants = request.Occupants;
        lease.StartDate = request.StartDate!.Value;
        lease.RentAmount = request.RentAmount;
        lease.DepositAmount = request.DepositAmount;
    }

    private static Lease? ActiveLease(Room room) => room.Leases.FirstOrDefault(lease => lease.EndDate is null);

    private static RoomDto ToDto(Room room)
    {
        var lease = ActiveLease(room);
        var tenancy = lease is null
            ? null
            : new TenancyDto(lease.TenantId, lease.Tenant.FullName, lease.Tenant.Phone, lease.Occupants,
                lease.StartDate, lease.RentAmount, lease.DepositAmount);
        return new RoomDto(room.Id, room.PropertyId, room.Code, room.Floor, room.BaseRent, tenancy);
    }

    private static AppException Invalid(string code, string message) => new(ErrorKind.Validation, code, message);
}
