using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SoTro.Application.DTOs.Invoices;
using SoTro.Application.DTOs.Readings;
using SoTro.Application.Interfaces.Services;
using SoTro.Application.Services;
using SoTro.Domain.Entities;
using SoTro.Domain.Enums;
using SoTro.Domain.Exceptions;
using SoTro.Infrastructure.Data;
using SoTro.Infrastructure.Repositories;

namespace SoTro.Tests;

/// <summary>Thu tiền, chuyển nợ giữa các kỳ và công nợ. Chạy trên SQLite trong bộ nhớ.</summary>
public sealed class PaymentTests : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly Guid _alice = Guid.NewGuid();
    private readonly Guid _bob = Guid.NewGuid();
    private readonly Guid _house = Guid.NewGuid();
    private readonly Guid _room = Guid.NewGuid();
    private readonly FakeClock _clock = new();

    private static readonly DateOnly November = new(2026, 11, 1);
    private static readonly DateOnly December = new(2026, 12, 1);
    private static readonly DateOnly January = new(2027, 1, 1);

    // Mỗi tháng: tiền phòng 3.000.000 + 50 kWh × 4.000 + nước 50.000.
    private const long Monthly = 3_250_000;

    private sealed record FakeUser(Guid? UserId) : ICurrentUser;

    // Đổi được ngày hôm nay để đi qua nhiều kỳ.
    private sealed class FakeClock : TimeProvider
    {
        public DateOnly Day { get; set; } = new(2026, 12, 1);
        public override DateTimeOffset GetUtcNow() =>
            new(Day.ToDateTime(new TimeOnly(3, 0)), TimeSpan.Zero);
    }

    public PaymentTests()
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
        db.Leases.Add(NewLease("Anh Tuấn", November));
        db.PricingConfigs.Add(new PricingConfig
        {
            Id = Guid.NewGuid(), OwnerId = _alice, PropertyId = _house, EffectiveFrom = November,
            ElectricityMode = ElectricityMode.Flat, ElectricityPrice = 4_000,
            WaterMode = WaterMode.PerRoom, WaterPrice = 50_000, InvoiceDueDay = 5,
        });
        db.SaveChanges();
    }

    public void Dispose() => _connection.Dispose();

    // ---- Thu tiền ----

    [Fact]
    public async Task Partial_payment_lowers_the_remaining_and_the_qr()
    {
        var invoice = await Issue(November);

        var after = await Pay(invoice.Id, 1_000_000);

        Assert.Equal(InvoiceStatus.Issued, after.Status);
        Assert.Equal(1_000_000, after.PaidAmount);
        Assert.Equal(2_250_000, after.Remaining);
        Assert.Contains("amount=2250000&", after.Payment!.QrImageUrl);
    }

    [Fact]
    public async Task Paid_invoice_has_no_qr_and_is_never_overdue()
    {
        var invoice = await Issue(November);
        await Pay(invoice.Id, 1_000_000);
        var paid = await Pay(invoice.Id, 2_250_000);
        _clock.Day = new DateOnly(2027, 1, 15);

        var later = await Invoices(_alice).GetAsync(invoice.Id, default);
        Assert.Equal(0, paid.Remaining);
        Assert.Null(later.Payment);
        Assert.False(later.Overdue);
        Assert.Empty((await Payments(_alice).ListDebtsAsync(_house, default)).Debts);
    }

    [Fact]
    public async Task Voided_payment_stays_in_history_but_does_not_count()
    {
        var invoice = await Issue(November);
        var paid = await Pay(invoice.Id, 1_000_000);
        var paymentId = Assert.Single(paid.Payments).Id;

        var voided = await Payments(_alice).VoidAsync(invoice.Id, paymentId, Reason(), default);

        Assert.Equal(Monthly, voided.Remaining);
        Assert.True(Assert.Single(voided.Payments).Voided);
        var again = await Assert.ThrowsAsync<AppException>(
            () => Payments(_alice).VoidAsync(invoice.Id, paymentId, Reason(), default));
        Assert.Equal("payment_voided", again.Code);
    }

    [Fact]
    public async Task Bad_payments_are_rejected()
    {
        await SaveReading(November, 150);
        var draft = (await Invoices(_alice).GenerateAsync(_house, November, default)).Invoices[0].Id;
        Assert.Equal("invoice_not_payable", (await Fails(() => Pay(draft, 1))).Code);

        await Invoices(_alice).IssueAsync(draft, default);
        Assert.Equal("amount_required", (await Fails(() => Pay(draft, 0))).Code);
        Assert.Equal("paid_on_future", (await Fails(() => Pay(draft, 1, _clock.Day.AddDays(1)))).Code);
        Assert.Equal("payment_not_found",
            (await Fails(() => Payments(_alice).VoidAsync(draft, Guid.NewGuid(), Reason(), default))).Code);
    }

    [Fact]
    public async Task Invoice_with_money_received_cannot_be_voided()
    {
        var invoice = await Issue(November);
        await Pay(invoice.Id, 1_000_000);

        var error = await Fails(() => Invoices(_alice).VoidAsync(invoice.Id, Reason(), default));

        Assert.Equal("invoice_has_payments", error.Code);
    }

    [Fact]
    public async Task Other_owner_cannot_collect_or_see_debts()
    {
        var invoice = await Issue(November);
        var actions = new Func<Task>[]
        {
            () => Payments(_bob).AddAsync(invoice.Id, Money(1, _clock.Day), default),
            () => Payments(_bob).VoidAsync(invoice.Id, Guid.NewGuid(), Reason(), default),
            () => Payments(_bob).ListDebtsAsync(_house, default),
        };
        foreach (var action in actions)
            Assert.Equal(ErrorKind.NotFound, (await Fails(action)).Kind);
    }

    // ---- Chuyển nợ ----

    [Fact]
    public async Task Unpaid_amount_moves_to_the_next_invoice_and_is_counted_once()
    {
        var november = await Issue(November);
        await Pay(november.Id, 1_000_000);

        var december = await Issue(December);

        var carry = Assert.Single(december.Lines, line => line.Kind == BillLineKind.CarryOver);
        Assert.Equal(("Nợ kỳ trước", 2_250_000L, "Kỳ 11/2026"), (carry.Name, carry.Amount, carry.Note!));
        Assert.Equal(Monthly + 2_250_000, december.Total);

        var old = await Invoices(_alice).GetAsync(november.Id, default);
        Assert.Equal(december.Id, old.CarriedToInvoiceId);
        Assert.Equal(December, old.CarriedToPeriod);
        Assert.Null(old.Payment);
        Assert.False(old.Overdue);
        Assert.Equal("invoice_carried", (await Fails(() => Pay(november.Id, 1))).Code);
        Assert.Equal("invoice_carried",
            (await Fails(() => Invoices(_alice).VoidAsync(november.Id, Reason(), default))).Code);

        var debts = await Payments(_alice).ListDebtsAsync(_house, default);
        Assert.Equal(Monthly + 2_250_000, debts.Total);
        Assert.Equal(december.Id, Assert.Single(debts.Debts).InvoiceId);
    }

    [Fact]
    public async Task Voiding_the_newer_invoice_gives_the_debt_back()
    {
        var november = await Issue(November);
        var december = await Issue(December);

        await Invoices(_alice).VoidAsync(december.Id, Reason(), default);

        Assert.Null((await Invoices(_alice).GetAsync(november.Id, default)).CarriedToInvoiceId);
        Assert.Equal(Monthly, (await Payments(_alice).ListDebtsAsync(_house, default)).Total);
        var again = await Issue(December);
        Assert.Equal(Monthly * 2, again.Total);
    }

    [Fact]
    public async Task Overpayment_reduces_the_next_invoice()
    {
        var november = await Issue(November);
        var overpaid = await Pay(november.Id, 4_000_000);
        Assert.Equal(-750_000, overpaid.Remaining);
        Assert.Null(overpaid.Payment);

        var december = await Issue(December);

        Assert.Contains(december.Lines, line => line.Name == "Tiền trả dư kỳ trước" && line.Amount == -750_000);
        Assert.Equal(2_500_000, december.Total);
    }

    [Fact]
    public async Task Credit_larger_than_the_bill_keeps_rolling_forward()
    {
        var november = await Issue(November);
        await Pay(november.Id, 10_000_000);

        var december = await Issue(December);
        var january = await Issue(January);

        Assert.Equal(-3_500_000, december.Total);
        Assert.Null(december.Payment);
        Assert.Equal(-250_000, january.Total);
        Assert.Empty((await Payments(_alice).ListDebtsAsync(_house, default)).Debts);
    }

    [Fact]
    public async Task Payment_after_drafting_makes_the_draft_outdated()
    {
        var november = await Issue(November);
        var draft = await Draft(December);
        await Pay(november.Id, Monthly);

        Assert.True((await Invoices(_alice).GetAsync(draft, default)).Outdated);
        Assert.Equal("draft_outdated", (await Fails(() => Invoices(_alice).IssueAsync(draft, default))).Code);

        await Invoices(_alice).GenerateAsync(_house, December, default);
        var refreshed = await Invoices(_alice).IssueAsync(draft, default);
        Assert.DoesNotContain(refreshed.Lines, line => line.Kind == BillLineKind.CarryOver);
        Assert.Equal(Monthly, refreshed.Total);
    }

    [Fact]
    public async Task New_tenant_does_not_inherit_the_old_debt()
    {
        await Issue(November);
        using (var db = Db(_alice))
        {
            db.Leases.Single().EndDate = new DateOnly(2026, 11, 30);
            db.Leases.Add(NewLease("Chị Mai", December));
            db.SaveChanges();
        }

        var december = await Issue(December);

        Assert.Equal(Monthly, december.Total);
        var debts = (await Payments(_alice).ListDebtsAsync(_house, default)).Debts;
        Assert.Equal(new[] { "Anh Tuấn", "Chị Mai" }, debts.Select(debt => debt.TenantName).Order());
    }

    // ---- Công nợ ----

    [Fact]
    public async Task Debt_age_follows_the_oldest_unpaid_period()
    {
        await Issue(November);               // hạn 05/12
        await Issue(December);               // hạn 05/01
        var january = await Issue(January);  // hạn 05/02
        _clock.Day = new DateOnly(2027, 1, 15);

        var debt = Assert.Single((await Payments(_alice).ListDebtsAsync(_house, default)).Debts);
        Assert.Equal(Monthly * 3, debt.Amount);
        Assert.Equal(new DateOnly(2026, 12, 5), debt.SinceDueDate);
        Assert.Equal(41, debt.DaysOverdue);

        // Trả đủ phần nợ cũ thì chỉ còn tiền kỳ này, chưa quá hạn.
        await Pay(january.Id, Monthly * 2);
        var rest = Assert.Single((await Payments(_alice).ListDebtsAsync(_house, default)).Debts);
        Assert.Equal(Monthly, rest.Amount);
        Assert.Equal(january.DueDate, rest.SinceDueDate);
        Assert.Equal(0, rest.DaysOverdue);
    }

    [Fact]
    public async Task Tenant_link_shows_what_is_left_to_pay()
    {
        var november = await Issue(November);
        await Pay(november.Id, 1_000_000);
        var open = await Invoices(null).GetPublicAsync(november.PublicToken!, default);
        Assert.Equal((1_000_000L, 2_250_000L), (open.PaidAmount, open.Remaining));

        await Issue(December);
        var carried = await Invoices(null).GetPublicAsync(november.PublicToken!, default);
        Assert.Equal(December, carried.CarriedToPeriod);
        Assert.Null(carried.Payment);
    }

    // Làm tròn tiền kỳ này, nợ cũ giữ đúng từng đồng.
    [Fact]
    public void Rounding_does_not_touch_the_carried_amount()
    {
        var invoice = new Invoice
        {
            RoundToThousand = true,
            Lines =
            [
                new InvoiceLine { Kind = BillLineKind.Rent, Amount = 3_000_400 },
                new InvoiceLine { Kind = BillLineKind.CarryOver, Amount = 1_234 },
            ],
        };

        invoice.UpdateTotal();

        Assert.Equal(3_001_234, invoice.Total);
    }

    // ---- Hỗ trợ ----

    private AppDbContext Db(Guid? userId) => new(
        new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).UseSnakeCaseNamingConvention().Options,
        new FakeUser(userId));

    // Mỗi lần gọi dùng một DbContext mới, giống mỗi request.
    private InvoiceService Invoices(Guid? userId) => InvoicesOn(Db(userId));

    private InvoiceService InvoicesOn(AppDbContext db) => new(
        new InvoiceRepository(db), Readings(db), new PropertyRepository(db),
        new BankAccountRepository(db), new PricingRepository(db), db, _clock);

    private PaymentService Payments(Guid? userId)
    {
        var db = Db(userId);
        return new PaymentService(
            new InvoiceRepository(db), new PropertyRepository(db), InvoicesOn(db), new BankFeedRepository(db), db, _clock);
    }

    private ReadingService Readings(AppDbContext db) => new(
        new MeterReadingRepository(db), new RoomRepository(db), new PropertyRepository(db), new PricingRepository(db),
        new ServiceFeeRepository(db), new InvoiceRepository(db), db, _clock);

    private Task SaveReading(DateOnly period, decimal current) => Readings(Db(_alice)).SaveAsync(
        _house,
        new SaveReadingsRequest
        {
            Period = period,
            Readings =
            [
                new ReadingInput
                {
                    RoomId = _room, Kind = MeterKind.Electricity, PreviousValue = current - 50, CurrentValue = current,
                },
            ],
        },
        default);

    // Chốt 50 kWh cho kỳ rồi tạo nháp. Hôm nay là ngày 1 của tháng sau kỳ.
    private async Task<Guid> Draft(DateOnly period)
    {
        _clock.Day = period.AddMonths(1);
        var months = (period.Year - November.Year) * 12 + period.Month - November.Month;
        await SaveReading(period, 150 + months * 50);
        var list = await Invoices(_alice).GenerateAsync(_house, period, default);
        return list.Invoices.First(item => item.Status == InvoiceStatus.Draft).Id;
    }

    private async Task<InvoiceDto> Issue(DateOnly period) =>
        await Invoices(_alice).IssueAsync(await Draft(period), default);

    private Task<InvoiceDto> Pay(Guid invoiceId, long amount, DateOnly? paidOn = null) =>
        Payments(_alice).AddAsync(invoiceId, Money(amount, paidOn ?? _clock.Day), default);

    private static PaymentRequest Money(long amount, DateOnly paidOn) =>
        new() { Amount = amount, Method = PaymentMethod.Cash, PaidOn = paidOn };

    private static VoidRequest Reason() => new() { Reason = "Ghi nhầm" };

    private static Task<AppException> Fails(Func<Task> action) => Assert.ThrowsAsync<AppException>(action);

    private Lease NewLease(string name, DateOnly start)
    {
        var tenant = new Tenant { Id = Guid.NewGuid(), OwnerId = _alice, FullName = name };
        return new Lease
        {
            Id = Guid.NewGuid(), OwnerId = _alice, RoomId = _room, TenantId = tenant.Id, Tenant = tenant,
            StartDate = start, Occupants = 1, RentAmount = 3_000_000,
        };
    }

    private static User Owner(Guid id, string email) => new()
    {
        Id = id, Email = email, PasswordHash = "x", SecurityStamp = "x", FullName = "Chủ trọ",
    };
}
