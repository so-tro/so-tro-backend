using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SoTro.Application.DTOs.Rooms;
using SoTro.Application.Interfaces.Services;
using SoTro.Application.Services;
using SoTro.Domain.Entities;
using SoTro.Domain.Exceptions;
using SoTro.Infrastructure.Data;
using SoTro.Infrastructure.Repositories;

namespace SoTro.Tests;

/// <summary>Phòng, nhận phòng, trả phòng và tách dữ liệu giữa chủ trọ. Chạy trên SQLite trong bộ nhớ.</summary>
public sealed class RoomServiceTests : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly Guid _alice = Guid.NewGuid();
    private readonly Guid _bob = Guid.NewGuid();
    private readonly Guid _house = Guid.NewGuid();

    private sealed record FakeUser(Guid? UserId) : ICurrentUser;

    public RoomServiceTests()
    {
        _connection.Open();
        using var db = Db(_alice);
        db.Database.EnsureCreated();
        db.Users.AddRange(Owner(_alice, "a@example.com"), Owner(_bob, "b@example.com"));
        db.Properties.Add(new Property
        {
            Id = _house, OwnerId = _alice, Name = "Hoa Sen", Province = "Hà Nội", Ward = "Cầu Giấy", AddressLine = "12",
        });
        db.SaveChanges();
    }

    public void Dispose() => _connection.Dispose();

    [Fact]
    public async Task Bulk_create_names_by_floor_and_skips_existing()
    {
        Assert.Equal(new BulkRoomResult(6, 0), await Bulk(2, 3));
        Assert.Equal(new BulkRoomResult(3, 6), await Bulk(3, 3));

        var codes = (await Service(_alice).ListAsync(_house, default)).Select(room => room.Code);
        Assert.Equal(new[] { "101", "102", "103", "201", "202", "203", "301", "302", "303" }, codes);
    }

    [Fact]
    public async Task Move_in_then_checkout_frees_the_room_and_keeps_history()
    {
        var room = await OneRoom();
        var occupied = await Service(_alice).MoveInAsync(room.Id, Tenancy("2026-03-01"), default);
        Assert.Equal("Anh Hùng", occupied.Tenancy!.FullName);

        var again = await Assert.ThrowsAsync<AppException>(
            () => Service(_alice).MoveInAsync(room.Id, Tenancy("2026-04-01"), default));
        Assert.Equal("room_occupied", again.Code);

        await Service(_alice).CheckoutAsync(occupied.Tenancy.TenantId, Checkout("2026-06-30", 1_000_000), default);
        Assert.Null(Assert.Single(await Service(_alice).ListAsync(_house, default)).Tenancy);

        var delete = await Assert.ThrowsAsync<AppException>(() => Service(_alice).DeleteAsync(room.Id, default));
        Assert.Equal("room_has_history", delete.Code);

        var overlap = await Assert.ThrowsAsync<AppException>(
            () => Service(_alice).MoveInAsync(room.Id, Tenancy("2026-06-01"), default));
        Assert.Equal("start_date_overlap", overlap.Code);
        await Service(_alice).MoveInAsync(room.Id, Tenancy("2026-07-01"), default);
    }

    [Fact]
    public async Task Checkout_rejects_bad_date_and_refund()
    {
        var room = await OneRoom();
        var tenancy = (await Service(_alice).MoveInAsync(room.Id, Tenancy("2026-03-01"), default)).Tenancy!;

        var date = await Assert.ThrowsAsync<AppException>(
            () => Service(_alice).CheckoutAsync(tenancy.TenantId, Checkout("2026-02-01", 0), default));
        var refund = await Assert.ThrowsAsync<AppException>(
            () => Service(_alice).CheckoutAsync(tenancy.TenantId, Checkout("2026-04-01", 9_000_000), default));

        Assert.Equal("end_date_before_start", date.Code);
        Assert.Equal("refund_exceeds_deposit", refund.Code);
    }

    [Fact]
    public async Task Other_owner_cannot_touch_rooms_or_tenants()
    {
        var room = await OneRoom();
        var tenancy = (await Service(_alice).MoveInAsync(room.Id, Tenancy("2026-03-01"), default)).Tenancy!;

        var actions = new Func<Task>[]
        {
            () => Service(_bob).ListAsync(_house, default),
            () => Service(_bob).CreateBulkAsync(_house, new BulkRoomRequest { Floors = 1, RoomsPerFloor = 1 }, default),
            () => Service(_bob).DeleteAsync(room.Id, default),
            () => Service(_bob).MoveInAsync(room.Id, Tenancy("2026-03-01"), default),
            () => Service(_bob).UpdateTenancyAsync(tenancy.TenantId, Tenancy("2026-03-01"), default),
            () => Service(_bob).CheckoutAsync(tenancy.TenantId, Checkout("2026-04-01", 0), default),
        };

        foreach (var action in actions)
            Assert.Equal(ErrorKind.NotFound, (await Assert.ThrowsAsync<AppException>(action)).Kind);
    }

    [Fact]
    public async Task Property_shows_room_counts_and_unused_room_can_be_deleted()
    {
        await Bulk(1, 3);
        var list = await Service(_alice).ListAsync(_house, default);
        await Service(_alice).MoveInAsync(list[0].Id, Tenancy("2026-03-01"), default);
        await Service(_alice).DeleteAsync(list[2].Id, default);

        var db = Db(_alice);
        var properties = new PropertyService(
            new PropertyRepository(db), new RoomRepository(db), db, new FakeUser(_alice));
        var house = Assert.Single(await properties.ListAsync(default));

        Assert.Equal((2, 1), (house.RoomCount, house.OccupiedCount));
    }

    // ---- Hỗ trợ ----

    private AppDbContext Db(Guid userId) => new(
        new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).UseSnakeCaseNamingConvention().Options,
        new FakeUser(userId));

    // Mỗi lần gọi dùng một DbContext mới, giống mỗi request.
    private RoomService Service(Guid userId)
    {
        var db = Db(userId);
        return new RoomService(new RoomRepository(db), new PropertyRepository(db), db);
    }

    private Task<BulkRoomResult> Bulk(int floors, int perFloor) => Service(_alice).CreateBulkAsync(
        _house, new BulkRoomRequest { Floors = floors, RoomsPerFloor = perFloor, BaseRent = 1_300_000 }, default);

    private Task<RoomDto> OneRoom() => Service(_alice).CreateAsync(
        _house, new RoomRequest { Code = "101", Floor = 1, BaseRent = 1_300_000 }, default);

    private static TenancyRequest Tenancy(string start) => new()
    {
        FullName = "Anh Hùng", Occupants = 2, StartDate = DateOnly.Parse(start),
        RentAmount = 1_300_000, DepositAmount = 1_300_000,
    };

    private static CheckoutRequest Checkout(string end, long refund) =>
        new() { EndDate = DateOnly.Parse(end), DepositRefund = refund };

    private static User Owner(Guid id, string email) => new()
    {
        Id = id, Email = email, PasswordHash = "x", SecurityStamp = "x", FullName = "Chủ trọ",
    };
}
