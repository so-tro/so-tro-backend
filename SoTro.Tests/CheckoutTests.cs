using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SoTro.Application.DTOs.Invoices;
using SoTro.Application.DTOs.Readings;
using SoTro.Application.DTOs.Rooms;
using SoTro.Application.Interfaces.Services;
using SoTro.Application.Services;
using SoTro.Domain.Entities;
using SoTro.Domain.Enums;
using SoTro.Domain.Exceptions;
using SoTro.Infrastructure.Data;
using SoTro.Infrastructure.Repositories;

namespace SoTro.Tests;

/// <summary>Trả phòng: hóa đơn cuối, trừ cọc và hoàn tác. Chạy trên SQLite trong bộ nhớ.</summary>
public sealed class CheckoutTests : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly Guid _alice = Guid.NewGuid();
    private readonly Guid _bob = Guid.NewGuid();
    private readonly Guid _house = Guid.NewGuid();
    private readonly Guid _room = Guid.NewGuid();
    private readonly Guid _tenant = Guid.NewGuid();

    private static readonly DateOnly November = new(2026, 11, 1);
    private static readonly DateOnly December = new(2026, 12, 1);
    private static readonly DateOnly LeaveDay = new(2026, 12, 10);

    // Mỗi tháng: tiền phòng 3.000.000 + 50 kWh × 4.000 + nước 50.000.
    private const long Monthly = 3_250_000;
    private const long Deposit = 3_000_000;

    private sealed record FakeUser(Guid? UserId) : ICurrentUser;

    // Hôm nay cố định là 10/12/2026.
    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 12, 10, 3, 0, 0, TimeSpan.Zero);
    }

    public CheckoutTests()
    {
        _connection.Open();
        using var db = Db(_alice);
        db.Database.EnsureCreated();
        db.Users.AddRange(Owner(_alice, "a@example.com"), Owner(_bob, "b@example.com"));
        db.Properties.Add(new Property
        {
            Id = _house, OwnerId = _alice, Name = "Hoa Sen", Province = "Hà Nội", Ward = "x", AddressLine = "12",
        });
        db.Rooms.Add(new Room { Id = _room, OwnerId = _alice, PropertyId = _house, Code = "101", Floor = 1 });
        var tenant = new Tenant { Id = _tenant, OwnerId = _alice, FullName = "Anh Tuấn" };
        db.Leases.Add(new Lease
        {
            Id = Guid.NewGuid(), OwnerId = _alice, RoomId = _room, TenantId = _tenant, Tenant = tenant,
            StartDate = November, Occupants = 1, RentAmount = 3_000_000, DepositAmount = Deposit,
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

    // Đi ngày 10 vẫn trả đủ tiền phòng cả tháng.
    [Fact]
    public async Task Preview_shows_a_full_month_and_saves_nothing()
    {
        var preview = await Checkouts(_alice).PreviewAsync(_tenant, Request(), default);

        Assert.Equal(Monthly, preview.Invoice!.Total);
        Assert.Equal(Monthly, preview.Owing);
        Assert.Equal(Deposit, preview.Deposit);
        using var db = Db(_alice);
        Assert.Empty(db.Invoices);
        Assert.Empty(db.MeterReadings);
        Assert.Null(db.Leases.Single().EndDate);
    }

    [Fact]
    public async Task Checkout_bills_old_debt_deducts_deposit_and_frees_the_room()
    {
        await IssueNovember();

        var result = await Checkouts(_alice).CheckoutAsync(_tenant, Request(deducted: Deposit), default);

        Assert.Equal(Monthly * 2, result.Invoice!.Total);
        Assert.Equal(Monthly * 2, result.Owing);
        Assert.Equal(Monthly * 2 - Deposit, result.Invoice.Remaining);
        Assert.Equal(PaymentMethod.Deposit, Assert.Single(result.Invoice.Payments).Method);
        Assert.Equal(0, result.Kept);
        Assert.Null(result.Warning);
        using var db = Db(_alice);
        var lease = db.Leases.Single();
        Assert.Equal(LeaveDay, lease.EndDate);
        Assert.Equal(0, lease.DepositRefund);
    }

    [Fact]
    public async Task Unused_deposit_is_split_into_refund_and_kept()
    {
        var request = Request(deducted: 0, refund: 2_500_000);

        var result = await Checkouts(_alice).CheckoutAsync(_tenant, request, default);

        Assert.Equal((2_500_000L, 500_000L), (result.Refund, result.Kept));
        Assert.Equal(Monthly, result.Invoice!.Remaining);
    }

    [Fact]
    public async Task Issued_invoice_of_the_month_is_reused()
    {
        await Readings(Db(_alice)).SaveAsync(_house, Sheet(December, 200), default);
        var issued = await Invoices(Db(_alice)).GenerateAsync(_house, December, default);
        await Invoices(Db(_alice)).IssueAsync(issued.Invoices[0].Id, default);

        var request = Request();
        request.Readings = [];
        var result = await Checkouts(_alice).CheckoutAsync(_tenant, request, default);

        Assert.True(result.AlreadyIssued);
        Assert.Equal(issued.Invoices[0].Id, result.Invoice!.Id);
        Assert.Equal("Tháng 11/2026 chưa lập hóa đơn cho phòng này.", result.Warning);
    }

    [Fact]
    public async Task Skipping_the_invoice_still_deducts_old_debt()
    {
        await IssueNovember();
        var request = Request(deducted: 1_000_000);
        request.SkipInvoice = true;
        request.Readings = [];

        var result = await Checkouts(_alice).CheckoutAsync(_tenant, request, default);

        Assert.Null(result.Invoice);
        Assert.Equal(Monthly, result.Owing);
        var debts = await Payments(_alice).ListDebtsAsync(_house, default);
        Assert.Equal(Monthly - 1_000_000, debts.Total);
    }

    // Lỗi ở bước cuối thì số đã chốt, hóa đơn và ngày trả đều không được lưu.
    [Fact]
    public async Task Any_failure_rolls_everything_back()
    {
        // Cọc lớn hơn nợ, để lỗi chỉ xảy ra sau khi đã chốt số và phát hành hóa đơn.
        using (var setup = Db(_alice))
        {
            setup.Leases.Single().DepositAmount = 5_000_000;
            setup.SaveChanges();
        }

        var error = await Fails(() => Checkouts(_alice).CheckoutAsync(
            _tenant, Request(deducted: 4_000_000), default));

        Assert.Equal("deduct_exceeds_debt", error.Code);
        using var db = Db(_alice);
        Assert.Empty(db.Invoices);
        Assert.Empty(db.MeterReadings);
        Assert.Empty(db.Payments);
        Assert.Null(db.Leases.Single().EndDate);
    }

    [Fact]
    public async Task Bad_requests_are_rejected()
    {
        var noReadings = Request();
        noReadings.Readings = [];
        Assert.Equal("final_invoice_unavailable",
            (await Fails(() => Checkouts(_alice).CheckoutAsync(_tenant, noReadings, default))).Code);
        Assert.Equal("refund_exceeds_deposit",
            (await Fails(() => Checkouts(_alice).CheckoutAsync(
                _tenant, Request(deducted: Deposit, refund: 1), default))).Code);
        Assert.Equal(ErrorKind.NotFound,
            (await Fails(() => Checkouts(_bob).CheckoutAsync(_tenant, Request(), default))).Kind);
    }

    [Fact]
    public async Task Deposit_method_cannot_be_recorded_by_hand()
    {
        var invoice = await IssueNovember();

        var error = await Fails(() => Payments(_alice).AddAsync(invoice.Id,
            new PaymentRequest { Amount = 1, Method = PaymentMethod.Deposit, PaidOn = LeaveDay }, default));

        Assert.Equal("method_not_allowed", error.Code);
    }

    // ---- Hỗ trợ ----

    private AppDbContext Db(Guid? userId) => new(
        new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).UseSnakeCaseNamingConvention().Options,
        new FakeUser(userId));

    private static ReadingService Readings(AppDbContext db) => new(
        new MeterReadingRepository(db), new RoomRepository(db), new PropertyRepository(db), new PricingRepository(db),
        new ServiceFeeRepository(db), new InvoiceRepository(db), db, new FixedClock());

    private static InvoiceService Invoices(AppDbContext db) => new(
        new InvoiceRepository(db), Readings(db), new PropertyRepository(db),
        new BankAccountRepository(db), new PricingRepository(db), db, new FixedClock());

    private PaymentService Payments(Guid userId)
    {
        var db = Db(userId);
        return new PaymentService(
            new InvoiceRepository(db), new PropertyRepository(db), Invoices(db), new BankFeedRepository(db), db,
            new FixedClock());
    }

    // Các service dùng chung một DbContext, giống trong một request.
    private CheckoutService Checkouts(Guid userId)
    {
        var db = Db(userId);
        return new CheckoutService(
            new RoomRepository(db), new InvoiceRepository(db),
            new RoomService(new RoomRepository(db), new PropertyRepository(db), db),
            Readings(db), Invoices(db), db, new FixedClock());
    }

    private SaveReadingsRequest Sheet(DateOnly period, decimal current) => new()
    {
        Period = period,
        Readings =
        [
            new ReadingInput
            {
                RoomId = _room, Kind = MeterKind.Electricity, PreviousValue = current - 50, CurrentValue = current,
            },
        ],
    };

    private async Task<InvoiceDto> IssueNovember()
    {
        await Readings(Db(_alice)).SaveAsync(_house, Sheet(November, 150), default);
        var list = await Invoices(Db(_alice)).GenerateAsync(_house, November, default);
        return await Invoices(Db(_alice)).IssueAsync(list.Invoices[0].Id, default);
    }

    private CheckoutRequest Request(long deducted = 0, long refund = 0) => new()
    {
        EndDate = LeaveDay,
        DepositDeducted = deducted,
        DepositRefund = refund,
        Readings = Sheet(December, 200).Readings,
    };

    private static Task<AppException> Fails(Func<Task> action) => Assert.ThrowsAsync<AppException>(action);

    private static User Owner(Guid id, string email) => new()
    {
        Id = id, Email = email, PasswordHash = "x", SecurityStamp = "x", FullName = "Chủ trọ",
    };
}
