using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SoTro.Application.DTOs.Properties;
using SoTro.Application.Interfaces.Services;
using SoTro.Application.Services;
using SoTro.Domain.Entities;
using SoTro.Domain.Exceptions;
using SoTro.Infrastructure.Data;
using SoTro.Infrastructure.Repositories;

namespace SoTro.Tests;

/// <summary>Chủ trọ này không được thấy hay sửa nhà của chủ trọ khác. Chạy trên SQLite trong bộ nhớ.</summary>
public sealed class PropertyTenancyTests : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly Guid _alice = Guid.NewGuid();
    private readonly Guid _bob = Guid.NewGuid();

    private sealed record FakeUser(Guid? UserId) : ICurrentUser;

    public PropertyTenancyTests()
    {
        _connection.Open();
        using var db = Db(null);
        db.Database.EnsureCreated();
        db.Users.AddRange(Owner(_alice, "a@example.com"), Owner(_bob, "b@example.com"));
        db.SaveChanges();
    }

    public void Dispose() => _connection.Dispose();

    [Fact]
    public async Task Each_owner_only_lists_their_own_properties()
    {
        await Service(_alice).CreateAsync(Request("Nhà A"), default);
        await Service(_bob).CreateAsync(Request("Nhà B"), default);

        Assert.Equal("Nhà A", Assert.Single(await Service(_alice).ListAsync(default)).Name);
        Assert.Equal("Nhà B", Assert.Single(await Service(_bob).ListAsync(default)).Name);
    }

    [Fact]
    public async Task Other_owner_cannot_read_or_update()
    {
        var created = await Service(_alice).CreateAsync(Request("Nhà A"), default);

        var read = await Assert.ThrowsAsync<AppException>(() => Service(_bob).GetAsync(created.Id, default));
        var update = await Assert.ThrowsAsync<AppException>(
            () => Service(_bob).UpdateAsync(created.Id, Request("Chiếm"), default));

        Assert.Equal(ErrorKind.NotFound, read.Kind);
        Assert.Equal(ErrorKind.NotFound, update.Kind);
        Assert.Equal("Nhà A", (await Service(_alice).GetAsync(created.Id, default)).Name);
    }

    [Fact]
    public async Task Anonymous_sees_nothing_and_cannot_create()
    {
        await Service(_alice).CreateAsync(Request("Nhà A"), default);

        Assert.Empty(await Service(null).ListAsync(default));
        await Assert.ThrowsAsync<AppException>(() => Service(null).CreateAsync(Request("X"), default));
    }

    [Fact]
    public async Task Name_is_unique_per_owner_only()
    {
        await Service(_alice).CreateAsync(Request("Hoa Sen"), default);

        var duplicate = await Assert.ThrowsAsync<AppException>(
            () => Service(_alice).CreateAsync(Request("  hoa sen "), default));
        Assert.Equal("property_name_taken", duplicate.Code);

        await Service(_bob).CreateAsync(Request("Hoa Sen"), default);
    }

    [Fact]
    public async Task Update_keeps_its_own_name_and_trims_input()
    {
        var created = await Service(_alice).CreateAsync(Request("Hoa Sen"), default);
        var request = Request("Hoa Sen");
        request.AddressLine = "  Số 5  ";

        var updated = await Service(_alice).UpdateAsync(created.Id, request, default);

        Assert.Equal("Số 5", updated.AddressLine);
    }

    private AppDbContext Db(Guid? userId) => new(
        new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).UseSnakeCaseNamingConvention().Options,
        new FakeUser(userId));

    // Mỗi lần gọi dùng một DbContext mới, giống mỗi request.
    private PropertyService Service(Guid? userId)
    {
        var db = Db(userId);
        return new PropertyService(new PropertyRepository(db), new RoomRepository(db), db, new FakeUser(userId));
    }

    private static User Owner(Guid id, string email) => new()
    {
        Id = id,
        Email = email,
        PasswordHash = "x",
        SecurityStamp = "x",
        FullName = "Chủ trọ",
    };

    private static PropertyRequest Request(string name) => new()
    {
        Name = name,
        Province = "Hà Nội",
        Ward = "Cầu Giấy",
        AddressLine = "Số 12",
    };
}
