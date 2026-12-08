using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SoTro.Application.DTOs.Invoices;
using SoTro.Application.DTOs.Readings;
using SoTro.Application.Interfaces.Services;
using SoTro.Application.Services;
using SoTro.Domain.Billing;
using SoTro.Domain.Entities;
using SoTro.Domain.Enums;
using SoTro.Domain.Exceptions;
using SoTro.Infrastructure.Data;
using SoTro.Infrastructure.Repositories;

namespace SoTro.Tests;

/// <summary>Vòng đời hóa đơn và mã VietQR. Chạy trên SQLite trong bộ nhớ.</summary>
public sealed class InvoiceTests : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly Guid _alice = Guid.NewGuid();
    private readonly Guid _bob = Guid.NewGuid();
    private readonly Guid _house = Guid.NewGuid();
    private readonly Guid _room = Guid.NewGuid();
    private static readonly DateOnly November = new(2026, 11, 1);

    private sealed record FakeUser(Guid? UserId) : ICurrentUser;

    // Hôm nay cố định là 01/12/2026.
    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 12, 1, 3, 0, 0, TimeSpan.Zero);
    }

    public InvoiceTests()
    {
        _connection.Open();
        using var db = Db(_alice);
        db.Database.EnsureCreated();
        db.Users.AddRange(Owner(_alice, "a@example.com"), Owner(_bob, "b@example.com"));
        var account = new BankAccount
        {
            Id = Guid.NewGuid(), OwnerId = _alice, BankBin = "970436", BankName = "Vietcombank",
            AccountNumber = "0123456789", AccountName = "NGUYEN VAN AN",
        };
        db.BankAccounts.Add(account);
        db.Properties.Add(new Property
        {
            Id = _house, OwnerId = _alice, Name = "Hoa Sen", Province = "Hà Nội", Ward = "x", AddressLine = "12",
            BankAccountId = account.Id,
        });
        db.Rooms.Add(new Room { Id = _room, OwnerId = _alice, PropertyId = _house, Code = "101", Floor = 1 });
        var tenant = new Tenant { Id = Guid.NewGuid(), OwnerId = _alice, FullName = "Anh Tuấn" };
        db.Leases.Add(new Lease
        {
            Id = Guid.NewGuid(), OwnerId = _alice, RoomId = _room, TenantId = tenant.Id, Tenant = tenant,
            StartDate = November, Occupants = 1, RentAmount = 3_000_000,
        });
        db.PricingConfigs.Add(new PricingConfig
        {
            Id = Guid.NewGuid(), OwnerId = _alice, PropertyId = _house, EffectiveFrom = November,
            ElectricityMode = ElectricityMode.Flat, ElectricityPrice = 4_000,
            WaterMode = WaterMode.PerRoom, WaterPrice = 50_000, InvoiceDueDay = 5,
        });
        db.SaveChanges();
    }

    public void Dispose() => _connection.Dispose();

    [Fact]
    public async Task Generate_needs_readings_and_never_duplicates()
    {
        var before = await Invoices(_alice).GenerateAsync(_house, November, default);
        Assert.Empty(before.Invoices);
        Assert.Equal(1, before.MissingRooms);

        await SaveReading(150);
        await Invoices(_alice).GenerateAsync(_house, November, default);
        var again = await Invoices(_alice).GenerateAsync(_house, November, default);

        // 3.000.000 + 50 kWh × 4.000 + 50.000
        var invoice = Assert.Single(again.Invoices);
        Assert.Equal(3_250_000, invoice.Total);
        Assert.Equal(InvoiceStatus.Draft, invoice.Status);
        Assert.Null(invoice.Code);
    }

    [Fact]
    public async Task Adjustments_survive_recalculation()
    {
        var id = await Draft();
        await Invoices(_alice).AddAdjustmentAsync(id, Adjust("Giảm tháng đầu", -100_000), default);
        var added = await Invoices(_alice).AddAdjustmentAsync(id, Adjust("Sửa vòi", 30_000), default);
        Assert.Equal(3_180_000, added.Total);

        await SaveReading(160);
        await Invoices(_alice).GenerateAsync(_house, November, default);
        var refreshed = await Invoices(_alice).GetAsync(id, default);

        Assert.Equal(3_220_000, refreshed.Total);
        Assert.Equal(new[] { "Giảm tháng đầu", "Sửa vòi" }, refreshed.Lines.TakeLast(2).Select(line => line.Name));
        Assert.False(refreshed.Outdated);

        var removed = await Invoices(_alice).RemoveAdjustmentAsync(id, refreshed.Lines[^1].Id, default);
        Assert.Equal(3_190_000, removed.Total);

        var tooMuch = await Assert.ThrowsAsync<AppException>(
            () => Invoices(_alice).AddAdjustmentAsync(id, Adjust("x", -10_000_000), default));
        Assert.Equal("total_negative", tooMuch.Code);
    }

    [Fact]
    public async Task Outdated_draft_cannot_be_issued()
    {
        var id = await Draft();
        await SaveReading(200);

        Assert.True((await Invoices(_alice).GetAsync(id, default)).Outdated);
        var error = await Assert.ThrowsAsync<AppException>(
            () => Invoices(_alice).IssueAllAsync(_house, November, default));
        Assert.Equal("draft_outdated", error.Code);
    }

    [Fact]
    public async Task Issued_invoice_is_locked_and_keeps_its_snapshot()
    {
        var id = await Draft();
        var issued = await Invoices(_alice).IssueAsync(id, default);

        Assert.Matches("^NT1126P101[2-9A-Z]{4}$", issued.Code);
        Assert.Equal(32, issued.PublicToken!.Length);
        Assert.Equal(new DateOnly(2026, 12, 5), issued.DueDate);
        Assert.Contains("970436-0123456789", issued.Payment!.QrImageUrl);
        Assert.Contains($"amount=3250000&addInfo={issued.Code}", issued.Payment.QrImageUrl);

        var locked = new Func<Task>[]
        {
            () => Invoices(_alice).AddAdjustmentAsync(id, Adjust("x", 1), default),
            () => Invoices(_alice).DeleteDraftAsync(id, default),
            () => Invoices(_alice).IssueAsync(id, default),
            () => SaveReading(170),
        };
        foreach (var action in locked)
            Assert.Equal(ErrorKind.Conflict, (await Assert.ThrowsAsync<AppException>(action)).Kind);

        // Đổi tên nhà không làm đổi hóa đơn đã phát hành.
        using (var db = Db(_alice))
        {
            db.Properties.Single().Name = "Tên mới";
            db.SaveChanges();
        }
        var open = await Invoices(null).GetPublicAsync(issued.PublicToken, default);
        Assert.Equal("Hoa Sen", open.PropertyName);
        Assert.Equal(3_250_000, open.Total);
    }

    [Fact]
    public async Task Void_unlocks_readings_and_allows_a_new_invoice()
    {
        var id = await Draft();
        var issued = await Invoices(_alice).IssueAsync(id, default);
        var voided = await Invoices(_alice).VoidAsync(id, new VoidRequest { Reason = "Nhập nhầm số" }, default);

        Assert.Null(voided.Payment);
        await SaveReading(170);
        var list = await Invoices(_alice).GenerateAsync(_house, November, default);

        Assert.Equal(new[] { InvoiceStatus.Draft, InvoiceStatus.Void }, list.Invoices.Select(item => item.Status));
        var open = await Invoices(null).GetPublicAsync(issued.PublicToken!, default);
        Assert.Equal(InvoiceStatus.Void, open.Status);
        Assert.Null(open.Payment);
    }

    [Fact]
    public async Task Draft_can_be_deleted_with_its_lines()
    {
        var id = await Draft();
        await Invoices(_alice).DeleteDraftAsync(id, default);

        using var db = Db(_alice);
        Assert.Empty(db.Invoices);
        Assert.Empty(db.InvoiceLines);
    }

    [Fact]
    public async Task Other_owner_and_wrong_token_see_nothing()
    {
        var id = await Draft();
        var actions = new Func<Task>[]
        {
            () => Invoices(_bob).GetAsync(id, default),
            () => Invoices(_bob).IssueAsync(id, default),
            () => Invoices(_bob).DeleteDraftAsync(id, default),
            () => Invoices(_bob).ListAsync(_house, November, default),
            () => Invoices(_bob).GenerateAsync(_house, November, default),
            () => Invoices(null).GetPublicAsync("khong-co", default),
        };
        foreach (var action in actions)
            Assert.Equal(ErrorKind.NotFound, (await Assert.ThrowsAsync<AppException>(action)).Kind);
    }

    // ---- VietQR ----

    // Tên có dấu cách và ký tự đặc biệt phải được mã hóa, không làm vỡ link.
    [Fact]
    public void Qr_image_url_carries_account_amount_and_content()
    {
        var url = VietQr.ImageUrl("970436", "0123456789", 1_848_000, "NT1126P105", "NGUYEN VAN AN & CO");

        Assert.Equal(
            "https://img.vietqr.io/image/970436-0123456789-compact2.png"
            + "?amount=1848000&addInfo=NT1126P105&accountName=NGUYEN%20VAN%20AN%20%26%20CO",
            url);
    }

    // ---- Hỗ trợ ----

    private AppDbContext Db(Guid? userId) => new(
        new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).UseSnakeCaseNamingConvention().Options,
        new FakeUser(userId));

    // Mỗi lần gọi dùng một DbContext mới, giống mỗi request.
    private InvoiceService Invoices(Guid? userId)
    {
        var db = Db(userId);
        return new InvoiceService(new InvoiceRepository(db), Readings(db), new PropertyRepository(db),
            new BankAccountRepository(db), new PricingRepository(db), db, new FixedClock());
    }

    private static ReadingService Readings(AppDbContext db) => new(
        new MeterReadingRepository(db), new RoomRepository(db), new PropertyRepository(db), new PricingRepository(db),
        new ServiceFeeRepository(db), new InvoiceRepository(db), db, new FixedClock());

    private Task SaveReading(decimal current) => Readings(Db(_alice)).SaveAsync(_house, new SaveReadingsRequest
    {
        Period = November,
        Readings =
        [
            new ReadingInput
            {
                RoomId = _room, Kind = MeterKind.Electricity, PreviousValue = 100, CurrentValue = current,
            },
        ],
    }, default);

    // Chốt số 50 kWh rồi tạo nháp.
    private async Task<Guid> Draft()
    {
        await SaveReading(150);
        return (await Invoices(_alice).GenerateAsync(_house, November, default)).Invoices[0].Id;
    }

    private static AdjustmentRequest Adjust(string name, long amount) => new() { Name = name, Amount = amount };

    private static User Owner(Guid id, string email) => new()
    {
        Id = id, Email = email, PasswordHash = "x", SecurityStamp = "x", FullName = "Chủ trọ",
    };
}
