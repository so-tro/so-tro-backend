using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SoTro.Application.DTOs.Reports;
using SoTro.Application.Interfaces.Services;
using SoTro.Application.Services;
using SoTro.Domain.Entities;
using SoTro.Domain.Enums;
using SoTro.Domain.Exceptions;
using SoTro.Infrastructure.Data;
using SoTro.Infrastructure.Repositories;

namespace SoTro.Tests;

/// <summary>Số liệu báo cáo, nhất là khi nợ đã chuyển kỳ. Chạy trên SQLite trong bộ nhớ.</summary>
public sealed class ReportTests : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly Guid _alice = Guid.NewGuid();
    private readonly Guid _bob = Guid.NewGuid();
    private readonly Guid _house = Guid.NewGuid();
    private readonly Guid _room = Guid.NewGuid();
    private readonly Guid _lease = Guid.NewGuid();

    private static readonly DateOnly November = new(2026, 11, 1);
    private static readonly DateOnly December = new(2026, 12, 1);

    private sealed record FakeUser(Guid? UserId) : ICurrentUser;

    public ReportTests()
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
        var tenant = new Tenant { Id = Guid.NewGuid(), OwnerId = _alice, FullName = "Anh Tuấn" };
        db.Leases.Add(new Lease
        {
            Id = _lease, OwnerId = _alice, RoomId = _room, TenantId = tenant.Id, Tenant = tenant,
            StartDate = November, Occupants = 1, RentAmount = 3_000_000,
        });
        db.SaveChanges();
    }

    public void Dispose() => _connection.Dispose();

    // Nợ 2 triệu của tháng 11 nằm trên hóa đơn tháng 12; tiền trả vào đó phải về tháng 11 trước.
    [Fact]
    public async Task Money_covers_the_oldest_month_first_and_debt_is_counted_once()
    {
        var november = Invoice(November, 3_000_000);
        var december = Invoice(December, 3_000_000, carried: 2_000_000);
        november.CarriedToInvoiceId = december.Id;
        Pay(november, 1_000_000, new DateOnly(2026, 11, 20), PaymentMethod.Cash);
        Pay(december, 2_500_000, new DateOnly(2026, 12, 5), PaymentMethod.BankTransfer);
        Save(december, november);

        var report = await Report(December);

        Assert.Equal(6, report.Months.Count);
        var (old, current) = (report.Months[^2], report.Months[^1]);
        Assert.Equal((3_000_000L, 3_000_000L, 0L, 1), (old.Billed, old.Collected, old.Outstanding, old.PaidInvoices));
        Assert.Equal((3_000_000L, 500_000L, 2_500_000L, 0),
            (current.Billed, current.Collected, current.Outstanding, current.PaidInvoices));
        Assert.Equal(new MoneyInDto(0, 2_500_000, 0), report.Received);
    }

    [Fact]
    public async Task Drafts_void_invoices_and_voided_payments_are_ignored()
    {
        var issued = Invoice(November, 3_000_000);
        Pay(issued, 1_000_000, November, PaymentMethod.Cash, voided: true);
        var draft = Invoice(December, 9_000_000);
        draft.Status = InvoiceStatus.Draft;
        var voided = Invoice(November, 9_000_000);
        voided.Status = InvoiceStatus.Void;
        Save(issued, draft, voided);

        var report = await Report(November);

        Assert.Equal((1, 3_000_000L, 0L), (report.Months[^1].Invoices, report.Months[^1].Billed, report.Months[^1].Collected));
        Assert.Equal(new MoneyInDto(0, 0, 0), report.Received);
    }

    [Fact]
    public async Task Consumption_is_summed_by_month_and_meter()
    {
        using (var db = Db(_alice))
        {
            db.MeterReadings.AddRange(Reading(MeterKind.Electricity, 50), Reading(MeterKind.Water, 4));
            db.SaveChanges();
        }

        var report = await Report(November);

        Assert.Equal((50m, 4m), (report.Months[^1].Electricity, report.Months[^1].Water));
        Assert.Equal(0, report.Months[0].Billed);
    }

    [Fact]
    public async Task Other_owner_cannot_read_the_report()
    {
        var service = Service(_bob);

        var error = await Assert.ThrowsAsync<AppException>(() => service.GetAsync(_house, November, default));

        Assert.Equal(ErrorKind.NotFound, error.Kind);
    }

    // ---- Hỗ trợ ----

    private AppDbContext Db(Guid? userId) => new(
        new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).UseSnakeCaseNamingConvention().Options,
        new FakeUser(userId));

    private ReportService Service(Guid userId)
    {
        var db = Db(userId);
        return new ReportService(new InvoiceRepository(db), new MeterReadingRepository(db), new PropertyRepository(db));
    }

    private Task<ReportDto> Report(DateOnly period) => Service(_alice).GetAsync(_house, period, default);

    // Hóa đơn dựng thẳng, không cần đi qua chốt số.
    private Invoice Invoice(DateOnly period, long charge, long carried = 0)
    {
        var invoice = new Invoice
        {
            Id = Guid.NewGuid(), OwnerId = _alice, PropertyId = _house, RoomId = _room, LeaseId = _lease,
            Period = period, Status = InvoiceStatus.Issued, RoomCode = "101", TenantName = "Anh Tuấn",
        };
        invoice.Lines.Add(Line(invoice, BillLineKind.Rent, charge, 1));
        if (carried != 0) invoice.Lines.Add(Line(invoice, BillLineKind.CarryOver, carried, 2));
        invoice.UpdateTotal();
        return invoice;
    }

    private InvoiceLine Line(Invoice invoice, BillLineKind kind, long amount, int number) => new()
    {
        Id = Guid.NewGuid(), OwnerId = _alice, InvoiceId = invoice.Id, LineNo = number, Kind = kind, Name = "x",
        Amount = amount,
    };

    private void Pay(Invoice invoice, long amount, DateOnly paidOn, PaymentMethod method, bool voided = false) =>
        invoice.Payments.Add(new Payment
        {
            Id = Guid.NewGuid(), OwnerId = _alice, InvoiceId = invoice.Id, Amount = amount, Method = method,
            PaidOn = paidOn, VoidedAt = voided ? DateTimeOffset.UtcNow : null,
        });

    // Hóa đơn được trỏ tới phải đứng trước trong danh sách để thỏa khóa ngoại.
    private void Save(params Invoice[] invoices)
    {
        using var db = Db(_alice);
        db.Invoices.AddRange(invoices);
        db.SaveChanges();
    }

    private MeterReading Reading(MeterKind kind, decimal used) => new()
    {
        Id = Guid.NewGuid(), OwnerId = _alice, RoomId = _room, Period = November, Kind = kind,
        PreviousValue = 100, CurrentValue = 100 + used, Consumption = used,
    };

    private static User Owner(Guid id, string email) => new()
    {
        Id = id, Email = email, PasswordHash = "x", SecurityStamp = "x", FullName = "Chủ trọ",
    };
}
