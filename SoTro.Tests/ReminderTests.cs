using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using SoTro.Application.DTOs.Reminders;
using SoTro.Application.Interfaces.Services;
using SoTro.Application.Services;
using SoTro.Domain.Entities;
using SoTro.Domain.Enums;
using SoTro.Domain.Exceptions;
using SoTro.Infrastructure.Data;
using SoTro.Infrastructure.Repositories;

namespace SoTro.Tests;

/// <summary>Nhắc nợ: danh sách phòng cần nhắc và lịch sử nhắc. Chạy trên SQLite trong bộ nhớ.</summary>
public sealed class ReminderTests : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly Guid _alice = Guid.NewGuid();
    private readonly Guid _bob = Guid.NewGuid();
    private readonly Guid _house = Guid.NewGuid();
    private readonly Guid _bobHouse = Guid.NewGuid();
    private readonly Guid _bobRoom = Guid.NewGuid();

    // Hôm nay là 14/12/2026 theo giờ Việt Nam.
    private static readonly DateTimeOffset Now = new(2026, 12, 14, 3, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly December = new(2026, 12, 1);
    private static readonly DateOnly November = new(2026, 11, 1);

    private sealed record FakeUser(Guid? UserId) : ICurrentUser;

    private sealed class Clock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }

    // SQLite không sắp xếp được DateTimeOffset nên trong test lưu dạng số.
    private sealed class TestDb(DbContextOptions<AppDbContext> options, ICurrentUser user) : AppDbContext(options, user)
    {
        protected override void ConfigureConventions(ModelConfigurationBuilder builder) =>
            builder.Properties<DateTimeOffset>().HaveConversion<DateTimeOffsetToBinaryConverter>();
    }

    public ReminderTests()
    {
        _connection.Open();
        using var db = Db(_alice);
        db.Database.EnsureCreated();
        db.Users.AddRange(MakeOwner(_alice, "a@example.com"), MakeOwner(_bob, "b@example.com"));
        db.Properties.AddRange(MakeHouse(_house, _alice, "Hoa Sen"), MakeHouse(_bobHouse, _bob, "Hoa Mai"));
        db.Rooms.Add(new Room { Id = _bobRoom, OwnerId = _bob, PropertyId = _bobHouse, Code = "201", Floor = 2 });
        db.SaveChanges();
    }

    public void Dispose() => _connection.Dispose();

    // ---- Danh sách ----

    [Fact]
    public async Task Lists_rooms_that_owe_with_contact_and_payment_link()
    {
        var invoice = Debt("101", "Anh Tuấn", "0912345678", 3_250_000, due: new DateOnly(2026, 12, 5));

        var list = await Reminders(_alice).ListAsync(_house, default);

        var item = Assert.Single(list.Reminders);
        Assert.Equal(3_250_000, list.Total);
        Assert.Equal(invoice, item.InvoiceId);
        Assert.Equal("101", item.RoomCode);
        Assert.Equal("Anh Tuấn", item.TenantName);
        Assert.Equal("0912345678", item.Phone);
        Assert.Equal(3_250_000, item.Amount);
        Assert.Equal(9, item.DaysOverdue);
        Assert.Equal("NT1226P101", item.InvoiceCode);
        Assert.Equal("token101", item.PublicToken);
        Assert.Equal(0, item.RemindCount);
        Assert.Null(item.LastRemindedAt);
    }

    [Fact]
    public async Task Rooms_not_owing_are_left_out_and_biggest_debt_comes_first()
    {
        Debt("101", "Anh Tuấn", null, 1_000_000);
        Debt("102", "Chị Mai", null, 3_000_000);
        var paid = Debt("103", "Anh Hùng", null, 2_000_000);
        AddPayment(paid, 2_000_000);
        Debt("104", "Chị Lan", null, 2_000_000, status: InvoiceStatus.Draft);

        var list = await Reminders(_alice).ListAsync(_house, default);

        Assert.Equal(["102", "101"], list.Reminders.Select(item => item.RoomCode));
        Assert.Equal(4_000_000, list.Total);
    }

    [Fact]
    public async Task Missing_phone_is_null_and_not_yet_due_room_has_zero_days_overdue()
    {
        Debt("101", "Anh Tuấn", null, 500_000, due: new DateOnly(2026, 12, 20));

        var item = Assert.Single((await Reminders(_alice).ListAsync(_house, default)).Reminders);

        Assert.Null(item.Phone);
        Assert.Equal(0, item.DaysOverdue);
    }

    [Fact]
    public async Task Another_owners_property_is_not_found()
    {
        var error = await Assert.ThrowsAsync<AppException>(() => Reminders(_alice).ListAsync(_bobHouse, default));

        Assert.Equal(ErrorKind.NotFound, error.Kind);
    }

    // ---- Ghi nhận ----

    [Fact]
    public async Task Logged_reminder_shows_count_last_time_and_channel()
    {
        var invoice = Debt("101", "Anh Tuấn", "0912345678", 3_000_000);

        var log = await Reminders(_alice).LogAsync(invoice, Request(ReminderChannel.Zalo), default);
        await Reminders(_alice).LogAsync(invoice, Request(ReminderChannel.Sms), default);

        Assert.Equal(ReminderChannel.Zalo, log.Channel);
        var item = Assert.Single((await Reminders(_alice).ListAsync(_house, default)).Reminders);
        Assert.Equal(2, item.RemindCount);
        Assert.Equal(ReminderChannel.Sms, item.LastChannel);
        Assert.NotNull(item.LastRemindedAt);
    }

    [Fact]
    public async Task Cannot_log_a_reminder_when_nothing_is_owed()
    {
        var paid = Debt("101", "Anh Tuấn", null, 1_000_000);
        AddPayment(paid, 1_000_000);
        var draft = Debt("102", "Chị Mai", null, 1_000_000, status: InvoiceStatus.Draft);
        var next = Debt("103", "Anh Hùng", null, 3_000_000);
        var carried = Debt("103", "Anh Hùng", null, 1_000_000, period: November, carriedTo: next);

        foreach (var id in new[] { paid, draft, carried })
        {
            var error = await Assert.ThrowsAsync<AppException>(
                () => Reminders(_alice).LogAsync(id, Request(ReminderChannel.Copy), default));
            Assert.Equal("nothing_to_remind", error.Code);
        }
    }

    [Fact]
    public async Task Log_rejects_unknown_invoice_blank_message_and_other_owners_invoice()
    {
        var invoice = Debt("101", "Anh Tuấn", null, 1_000_000);

        var unknown = await Assert.ThrowsAsync<AppException>(
            () => Reminders(_alice).LogAsync(Guid.NewGuid(), Request(ReminderChannel.Zalo), default));
        var blank = await Assert.ThrowsAsync<AppException>(() => Reminders(_alice).LogAsync(
            invoice, new ReminderRequest { Channel = ReminderChannel.Zalo, Message = "  " }, default));
        var foreign = await Assert.ThrowsAsync<AppException>(
            () => Reminders(_bob).LogAsync(invoice, Request(ReminderChannel.Zalo), default));

        Assert.Equal(ErrorKind.NotFound, unknown.Kind);
        Assert.Equal("message_required", blank.Code);
        Assert.Equal(ErrorKind.NotFound, foreign.Kind);
    }

    // ---- Hỗ trợ ----

    private AppDbContext Db(Guid? userId) => new TestDb(
        new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).UseSnakeCaseNamingConvention().Options,
        new FakeUser(userId));

    // Mỗi lần gọi dùng một DbContext mới, giống mỗi request.
    private ReminderService Reminders(Guid userId)
    {
        var db = Db(userId);
        var clock = new Clock();
        var invoices = new InvoiceService(
            new InvoiceRepository(db),
            new ReadingService(
                new MeterReadingRepository(db), new RoomRepository(db), new PropertyRepository(db),
                new PricingRepository(db), new ServiceFeeRepository(db), new InvoiceRepository(db), db, clock),
            new PropertyRepository(db), new BankAccountRepository(db), new PricingRepository(db), db, clock);
        var payments = new PaymentService(new InvoiceRepository(db), new PropertyRepository(db), invoices, db, clock);
        return new ReminderService(payments, new InvoiceRepository(db), new ReminderRepository(db), db);
    }

    private static ReminderRequest Request(ReminderChannel channel) =>
        new() { Channel = channel, Message = "Phòng 101 còn nợ 3.000.000đ" };

    // Thêm phòng, khách, đợt thuê và một hóa đơn đã phát hành chưa ai trả.
    private Guid Debt(
        string room, string tenantName, string? phone, long total, InvoiceStatus status = InvoiceStatus.Issued,
        DateOnly? period = null, DateOnly? due = null, Guid? carriedTo = null)
    {
        using var db = Db(_alice);
        var roomId = db.Rooms.IgnoreQueryFilters().Where(item => item.PropertyId == _house && item.Code == room)
            .Select(item => (Guid?)item.Id).FirstOrDefault();
        Guid leaseId;
        if (roomId is null)
        {
            roomId = Guid.NewGuid();
            var tenant = new Tenant { Id = Guid.NewGuid(), OwnerId = _alice, FullName = tenantName, Phone = phone };
            leaseId = Guid.NewGuid();
            db.Rooms.Add(new Room { Id = roomId.Value, OwnerId = _alice, PropertyId = _house, Code = room, Floor = 1 });
            db.Tenants.Add(tenant);
            db.Leases.Add(new Lease
            {
                Id = leaseId, OwnerId = _alice, RoomId = roomId.Value, TenantId = tenant.Id, StartDate = November,
                Occupants = 1, RentAmount = 3_000_000,
            });
            db.SaveChanges();
        }
        else
        {
            leaseId = db.Leases.IgnoreQueryFilters().First(item => item.RoomId == roomId).Id;
        }

        var id = Guid.NewGuid();
        db.Invoices.Add(new Invoice
        {
            Id = id, OwnerId = _alice, PropertyId = _house, RoomId = roomId.Value, LeaseId = leaseId,
            Period = period ?? December, Status = status, RoomCode = room, TenantName = tenantName, Total = total,
            Code = "NT1226P" + room + (period is null ? "" : "N"), PublicToken = "token" + room + (period is null ? "" : "N"), DueDate = due ?? new DateOnly(2026, 12, 5),
            CarriedToInvoiceId = carriedTo,
        });
        db.SaveChanges();
        return id;
    }

    private void AddPayment(Guid invoice, long amount)
    {
        using var db = Db(_alice);
        db.Payments.Add(new Payment
        {
            Id = Guid.NewGuid(), OwnerId = _alice, InvoiceId = invoice, Amount = amount,
            Method = PaymentMethod.Cash, PaidOn = December,
        });
        db.SaveChanges();
    }

    private static User MakeOwner(Guid id, string email) => new()
    {
        Id = id, Email = email, PasswordHash = "x", SecurityStamp = "x", FullName = "Chủ trọ",
    };

    private static Property MakeHouse(Guid id, Guid owner, string name) => new()
    {
        Id = id, OwnerId = owner, Name = name, Province = "Hà Nội", Ward = "x", AddressLine = "12",
    };
}
