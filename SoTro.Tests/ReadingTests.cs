using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SoTro.Application.DTOs.Readings;
using SoTro.Application.Interfaces.Services;
using SoTro.Application.Services;
using SoTro.Domain.Entities;
using SoTro.Domain.Enums;
using SoTro.Domain.Exceptions;
using SoTro.Infrastructure.Data;
using SoTro.Infrastructure.Repositories;

namespace SoTro.Tests;

/// <summary>Chốt số điện nước. Chạy trên SQLite trong bộ nhớ.</summary>
public sealed class ReadingTests : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly Guid _alice = Guid.NewGuid();
    private readonly Guid _house = Guid.NewGuid();
    private readonly Guid _rented = Guid.NewGuid();
    private readonly Guid _vacant = Guid.NewGuid();

    private static readonly DateOnly October = new(2026, 10, 1);
    private static readonly DateOnly November = new(2026, 11, 1);

    private sealed record FakeUser(Guid? UserId) : ICurrentUser;

    // Hôm nay cố định là 07/12/2026.
    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 12, 7, 3, 0, 0, TimeSpan.Zero);
    }

    public ReadingTests()
    {
        _connection.Open();
        using var db = Db(_alice);
        db.Database.EnsureCreated();
        db.Users.Add(new User
        {
            Id = _alice, Email = "a@example.com", PasswordHash = "x", SecurityStamp = "x", FullName = "Chủ trọ",
        });
        db.Properties.Add(new Property
        {
            Id = _house, OwnerId = _alice, Name = "Hoa Sen", Province = "Hà Nội", Ward = "Cầu Giấy", AddressLine = "12",
        });
        db.Rooms.AddRange(
            new Room { Id = _rented, OwnerId = _alice, PropertyId = _house, Code = "101", Floor = 1 },
            new Room { Id = _vacant, OwnerId = _alice, PropertyId = _house, Code = "102", Floor = 1 });
        var tenant = new Tenant { Id = Guid.NewGuid(), OwnerId = _alice, FullName = "Anh Tuấn" };
        db.Leases.Add(new Lease
        {
            Id = Guid.NewGuid(), OwnerId = _alice, RoomId = _rented, TenantId = tenant.Id, Tenant = tenant,
            StartDate = new DateOnly(2026, 10, 5), Occupants = 1,
        });
        db.SaveChanges();
    }

    public void Dispose() => _connection.Dispose();

    [Fact]
    public async Task Sheet_lists_only_rooms_rented_in_the_period()
    {
        var sheet = await Service(_alice).GetSheetAsync(_house, October, default);
        var row = Assert.Single(sheet.Rooms);
        Assert.Equal("Anh Tuấn", row.TenantName);

        Assert.Empty((await Service(_alice).GetSheetAsync(_house, new DateOnly(2026, 9, 1), default)).Rooms);
    }

    [Fact]
    public async Task Previous_value_is_typed_once_then_taken_from_last_period()
    {
        var missing = await Assert.ThrowsAsync<AppException>(() => Save(_alice, October, Input(null, 150)));
        Assert.Equal("previous_value_required", missing.Code);

        await Save(_alice, October, Input(100, 150));
        // Số cũ client gửi lên bị bỏ qua vì đã có kỳ trước.
        var meter = (await Save(_alice, November, Input(1, 210))).Rooms[0].Electricity;

        Assert.Equal(150, meter.PreviousValue);
        Assert.Equal(60, meter.Consumption);
        Assert.Equal(50, meter.AverageConsumption);
        Assert.True(meter.PreviousFromLastPeriod);
    }

    [Fact]
    public async Task Lower_value_needs_meter_replacement()
    {
        var lower = await Assert.ThrowsAsync<AppException>(() => Save(_alice, October, Input(2210, 15)));
        Assert.Equal("reading_decreased", lower.Code);

        var input = Input(2210, 15);
        input.OldMeterFinal = 2284;
        input.NewMeterStart = 0;
        var meter = (await Save(_alice, October, input)).Rooms[0].Electricity;

        Assert.Equal(89, meter.Consumption);
    }

    [Fact]
    public async Task Fixing_an_old_period_updates_the_next_one()
    {
        await Save(_alice, October, Input(100, 150));
        await Save(_alice, November, Input(null, 210));

        await Save(_alice, October, Input(100, 160));
        var meter = (await Service(_alice).GetSheetAsync(_house, November, default)).Rooms[0].Electricity;
        Assert.Equal(160, meter.PreviousValue);
        Assert.Equal(50, meter.Consumption);

        var tooHigh = await Assert.ThrowsAsync<AppException>(() => Save(_alice, October, Input(100, 500)));
        Assert.Equal("reading_conflicts_next", tooHigh.Code);
    }

    [Fact]
    public async Task Rejects_future_period_vacant_room_and_other_owner()
    {
        var future = await Assert.ThrowsAsync<AppException>(
            () => Save(_alice, new DateOnly(2027, 1, 1), Input(0, 1)));
        Assert.Equal("period_in_future", future.Code);

        var input = Input(0, 1);
        input.RoomId = _vacant;
        var vacant = await Assert.ThrowsAsync<AppException>(() => Save(_alice, October, input));
        Assert.Equal("room_not_in_period", vacant.Code);

        var other = await Assert.ThrowsAsync<AppException>(() => Save(Guid.NewGuid(), October, Input(0, 1)));
        Assert.Equal(ErrorKind.NotFound, other.Kind);
    }

    [Fact]
    public async Task Bill_uses_the_price_of_that_period_once_all_meters_are_in()
    {
        using (var db = Db(_alice))
        {
            db.PricingConfigs.AddRange(Price(November, 4_000), Price(new DateOnly(2026, 12, 1), 9_000));
            db.SaveChanges();
        }

        // Tháng 10 chưa có giá.
        var october = await Save(_alice, October, Input(100, 150));
        Assert.NotNull(october.BillingNotice);
        Assert.Null(october.Rooms[0].Bill);

        // Mới có điện, chưa có nước.
        var partial = await Save(_alice, November, Input(null, 250));
        Assert.Null(partial.BillingNotice);
        Assert.Null(partial.Rooms[0].Bill);

        var water = Input(10, 15);
        water.Kind = MeterKind.Water;
        var full = await Save(_alice, November, water);

        // 100 kWh × 4.000 + 5 m³ × 10.000, tiền phòng 0.
        Assert.Equal(450_000, full.Rooms[0].Bill!.Total);
    }

    // ---- Hỗ trợ ----

    private AppDbContext Db(Guid userId) => new(
        new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).UseSnakeCaseNamingConvention().Options,
        new FakeUser(userId));

    // Mỗi lần gọi dùng một DbContext mới, giống mỗi request.
    private ReadingService Service(Guid userId)
    {
        var db = Db(userId);
        return new ReadingService(new MeterReadingRepository(db), new RoomRepository(db),
            new PropertyRepository(db), new PricingRepository(db), new ServiceFeeRepository(db), new InvoiceRepository(db), db, new FixedClock());
    }

    private Task<ReadingSheetDto> Save(Guid userId, DateOnly period, ReadingInput input) =>
        Service(userId).SaveAsync(_house, new SaveReadingsRequest { Period = period, Readings = [input] }, default);

    private PricingConfig Price(DateOnly from, long electricity) => new()
    {
        Id = Guid.NewGuid(), OwnerId = _alice, PropertyId = _house, EffectiveFrom = from,
        ElectricityMode = ElectricityMode.Flat, ElectricityPrice = electricity,
        WaterMode = WaterMode.PerCubicMeter, WaterPrice = 10_000, InvoiceDueDay = 5,
    };

    private ReadingInput Input(decimal? previous, decimal current) => new()
    {
        RoomId = _rented, Kind = MeterKind.Electricity, PreviousValue = previous, CurrentValue = current,
    };
}
