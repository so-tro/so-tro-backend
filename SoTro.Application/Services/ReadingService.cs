using SoTro.Application.DTOs.Readings;
using SoTro.Application.Interfaces.Repositories;
using SoTro.Application.Interfaces.Services;
using SoTro.Domain.Billing;
using SoTro.Domain.Entities;
using SoTro.Domain.Enums;
using SoTro.Domain.Exceptions;

namespace SoTro.Application.Services;

/// <summary>Chốt số điện nước. Lưu cả bảng một lần nên không dùng CrudService.</summary>
public class ReadingService(
    IMeterReadingRepository readings,
    IRoomRepository rooms,
    IPropertyRepository properties,
    IPricingRepository pricing,
    IServiceFeeRepository serviceFees,
    IInvoiceRepository invoices,
    IUnitOfWork unitOfWork,
    TimeProvider clock) : IReadingService
{
    // Số kỳ gần nhất dùng để tính mức tiêu thụ trung bình.
    private const int AveragePeriods = 3;

    // ---- Đọc ----

    public async Task<ReadingSheetDto> GetSheetAsync(Guid propertyId, DateOnly period, CancellationToken ct)
    {
        await EnsurePropertyAsync(propertyId, ct);
        var month = FirstDay(period);
        var all = await readings.ListByPropertyAsync(propertyId, ct);
        return await ToSheetAsync(propertyId, month, all, ct);
    }

    // ---- Lưu ----

    // Sửa kỳ cũ thì số đầu của kỳ liền sau được cập nhật theo.
    public async Task<ReadingSheetDto> SaveAsync(Guid propertyId, SaveReadingsRequest request, CancellationToken ct)
    {
        await EnsurePropertyAsync(propertyId, ct);
        var month = FirstDay(request.Period!.Value);

        // Giờ Việt Nam là UTC+7.
        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime.AddHours(7));
        if (month > FirstDay(today))
            throw Invalid("period_in_future", "Chưa chốt số được cho kỳ chưa tới.");

        var all = await readings.ListByPropertyAsync(propertyId, ct);
        var roomsInPeriod = (await ListRoomsAsync(propertyId, month, all, ct)).ToDictionary(room => room.Id);

        var issued = await invoices.ListIssuedAsync(propertyId, ct);

        foreach (var input in request.Readings)
        {
            if (!roomsInPeriod.TryGetValue(input.RoomId, out var room))
                throw Invalid("room_not_in_period", $"Có phòng không thuê trong kỳ {month:MM/yyyy}.");
            Apply(room, month, input, all, issued);
        }

        await unitOfWork.SaveChangesAsync(ct);
        return await ToSheetAsync(propertyId, month, all, ct);
    }

    // Ghi một đồng hồ vào danh sách đang theo dõi, thêm mới nếu kỳ này chưa có.
    private void Apply(
        Room room, DateOnly month, ReadingInput input, List<MeterReading> all,
        HashSet<(Guid RoomId, DateOnly Period)> issued)
    {
        EnsureUnlocked(issued, room, month);
        var history = History(all, room.Id, input.Kind);
        var before = history.LastOrDefault(reading => reading.Period < month);
        var reading = history.FirstOrDefault(item => item.Period == month);
        var label = $"Phòng {room.Code}, {(input.Kind == MeterKind.Electricity ? "điện" : "nước")}";

        var previous = before?.CurrentValue ?? input.PreviousValue
            ?? throw Invalid("previous_value_required", $"{label}: kỳ đầu tiên cần nhập số cũ.");

        if (reading is null)
        {
            reading = new MeterReading
            {
                Id = Guid.NewGuid(),
                OwnerId = room.OwnerId,
                RoomId = room.Id,
                Period = month,
                Kind = input.Kind,
            };
            readings.Add(reading);
            all.Add(reading);
        }

        reading.PreviousValue = Round(previous);
        reading.CurrentValue = Round(input.CurrentValue!.Value);
        reading.OldMeterFinal = input.OldMeterFinal is { } final ? Round(final) : null;
        reading.NewMeterStart = reading.OldMeterFinal is null ? null : Round(input.NewMeterStart ?? 0);
        reading.Note = string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim();

        if (!reading.TryCalculate())
            throw Invalid("reading_decreased",
                $"{label}: số mới nhỏ hơn số cũ. Nếu đã thay đồng hồ thì đánh dấu thay đồng hồ.");

        var after = history.FirstOrDefault(item => item.Period > month);
        if (after is null) return;

        // Kỳ sau đổi theo, nên cũng không được đang khóa.
        if (after.PreviousValue != reading.CurrentValue) EnsureUnlocked(issued, room, after.Period);
        after.PreviousValue = reading.CurrentValue;
        if (!after.TryCalculate())
            throw Invalid("reading_conflicts_next",
                $"{label}: số này lớn hơn số đã chốt ở kỳ {after.Period:MM/yyyy}.");
    }

    private static void EnsureUnlocked(
        HashSet<(Guid RoomId, DateOnly Period)> issued, Room room, DateOnly period)
    {
        if (issued.Contains((room.Id, period)))
            throw new AppException(ErrorKind.Conflict, "reading_locked",
                $"Phòng {room.Code} đã phát hành hóa đơn kỳ {period:MM/yyyy}. Hủy hóa đơn đó rồi mới sửa số được.");
    }

    // ---- Dựng bảng ----

    private async Task<ReadingSheetDto> ToSheetAsync(
        Guid propertyId, DateOnly month, List<MeterReading> all, CancellationToken ct)
    {
        var list = await ListRoomsAsync(propertyId, month, all, ct);

        // Giá của đúng kỳ này, để kỳ cũ không bị tính theo giá mới.
        var config = await pricing.GetEffectiveAsync(propertyId, month, ct);
        var tiers = config?.ElectricityMode == ElectricityMode.Tiered
            ? (await pricing.GetTariffAsync(month, ct))?.Tiers.ToList() ?? []
            : [];
        var fees = await serviceFees.ListByPropertyAsync(propertyId, ct);
        var notice = config is null
            ? $"Chưa có giá điện nước áp dụng cho kỳ {month:MM/yyyy}."
            : config.ElectricityMode == ElectricityMode.Tiered && tiers.Count == 0
                ? $"Chưa có biểu giá điện bậc thang cho kỳ {month:MM/yyyy}."
                : null;

        // Chưa cấu hình giá thì vẫn cho nhập nước.
        var needsWater = config is null || config.WaterMode == WaterMode.PerCubicMeter;

        var issued = await invoices.ListIssuedAsync(propertyId, ct);

        var rows = list.Select(room =>
        {
            var lease = room.Leases.OrderByDescending(item => item.StartDate).FirstOrDefault();
            var electricity = ToMeter(History(all, room.Id, MeterKind.Electricity), month);
            var water = ToMeter(History(all, room.Id, MeterKind.Water), month);

            // Chỉ tính khi đã có đủ số cần thiết.
            var bill = notice is null && lease is not null && electricity.Consumption is { } kwh
                && (!needsWater || water.Consumption is not null)
                    ? BillCalculator.Calculate(new BillInput(config!, tiers, fees, lease.RentAmount, lease.Occupants,
                        kwh, water.Consumption ?? 0))
                    : null;

            return new ReadingRowDto(room.Id, room.Code, lease?.Tenant.FullName, electricity, water, bill,
                issued.Contains((room.Id, month)), lease?.Id);
        }).ToList();

        return new ReadingSheetDto(month, needsWater, notice, rows);
    }

    // Phòng có người thuê trong kỳ, hoặc đã có số của kỳ đó.
    private async Task<List<Room>> ListRoomsAsync(
        Guid propertyId, DateOnly month, List<MeterReading> all, CancellationToken ct)
    {
        var list = await rooms.ListWithLeasesBetweenAsync(propertyId, month, month.AddMonths(1).AddDays(-1), ct);
        return list
            .Where(room => room.Leases.Count > 0
                || all.Any(reading => reading.RoomId == room.Id && reading.Period == month))
            .ToList();
    }

    private static MeterDto ToMeter(List<MeterReading> history, DateOnly month)
    {
        var earlier = history.Where(reading => reading.Period < month).ToList();
        var current = history.FirstOrDefault(reading => reading.Period == month);
        var recent = earlier.TakeLast(AveragePeriods).ToList();

        return new MeterDto(
            current?.PreviousValue ?? earlier.LastOrDefault()?.CurrentValue,
            earlier.Count > 0,
            current?.CurrentValue,
            current?.Consumption,
            recent.Count == 0 ? null : Round(recent.Average(reading => reading.Consumption)),
            current?.OldMeterFinal,
            current?.NewMeterStart,
            current?.Note);
    }

    // ---- Hỗ trợ ----

    // Các kỳ của một đồng hồ, cũ trước mới sau.
    private static List<MeterReading> History(List<MeterReading> all, Guid roomId, MeterKind kind) =>
        all.Where(reading => reading.RoomId == roomId && reading.Kind == kind)
            .OrderBy(reading => reading.Period)
            .ToList();

    private async Task EnsurePropertyAsync(Guid id, CancellationToken ct)
    {
        if (await properties.GetByIdAsync(id, ct) is null)
            throw new AppException(ErrorKind.NotFound, "property_not_found", "Không tìm thấy nhà trọ.");
    }

    private static DateOnly FirstDay(DateOnly date) => new(date.Year, date.Month, 1);

    // Đồng hồ ghi tối đa 1 chữ số thập phân.
    private static decimal Round(decimal value) => Math.Round(value, 1, MidpointRounding.AwayFromZero);

    private static AppException Invalid(string code, string message) => new(ErrorKind.Validation, code, message);
}
