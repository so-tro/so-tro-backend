using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SoTro.Application.DTOs.Pricing;
using SoTro.Application.Interfaces.Services;
using SoTro.Application.Services;
using SoTro.Domain.Entities;
using SoTro.Domain.Enums;
using SoTro.Domain.Exceptions;
using SoTro.Infrastructure.Data;
using SoTro.Infrastructure.Repositories;

namespace SoTro.Tests;

/// <summary>Tài khoản nhận tiền, giá điện nước, phí dịch vụ. Chạy trên SQLite trong bộ nhớ.</summary>
public sealed class PricingTests : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly Guid _alice = Guid.NewGuid();
    private readonly Guid _bob = Guid.NewGuid();
    private readonly Guid _house = Guid.NewGuid();

    private sealed record FakeUser(Guid? UserId) : ICurrentUser;

    public PricingTests()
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
    public async Task Default_tariff_has_the_five_evn_tiers()
    {
        var data = await Pricing(_alice).GetAsync(_house, default);

        Assert.Null(data.Config);
        Assert.Equal(new long[] { 1901, 2289, 2894, 3456, 3844 }, data.Tariff!.Tiers.Select(t => t.UnitPrice));
        Assert.Equal(new int?[] { 100, 200, 400, 700, null }, data.Tariff.Tiers.Select(t => t.UpToKwh));
    }

    [Fact]
    public async Task Same_month_updates_and_later_month_keeps_old_price()
    {
        await Pricing(_alice).SaveAsync(_house, Request("2026-12-15", 4000), default);
        await Pricing(_alice).SaveAsync(_house, Request("2026-12-01", 4200), default);
        Assert.Equal(1, Db(_alice).PricingConfigs.Count());

        var saved = await Pricing(_alice).SaveAsync(_house, Request("2027-01-01", 4500), default);
        Assert.Equal(new DateOnly(2027, 1, 1), saved.Config!.EffectiveFrom);
        Assert.Equal(new long[] { 4200, 4500 },
            Db(_alice).PricingConfigs.OrderBy(c => c.EffectiveFrom).Select(c => c.ElectricityPrice).ToList());

        var early = await Assert.ThrowsAsync<AppException>(
            () => Pricing(_alice).SaveAsync(_house, Request("2026-12-01", 1), default));
        Assert.Equal("effective_month_too_early", early.Code);
    }

    [Fact]
    public async Task Bank_account_in_use_cannot_be_deleted()
    {
        var account = await Accounts(_alice).CreateAsync(Account(), default);
        Assert.Equal("NGUYEN VAN AN", account.AccountName);

        var request = Request("2026-12-01", 4000);
        request.BankAccountId = account.Id;
        await Pricing(_alice).SaveAsync(_house, request, default);

        var delete = await Assert.ThrowsAsync<AppException>(() => Accounts(_alice).DeleteAsync(account.Id, default));
        Assert.Equal("bank_account_in_use", delete.Code);

        request.BankAccountId = null;
        await Pricing(_alice).SaveAsync(_house, request, default);
        await Accounts(_alice).DeleteAsync(account.Id, default);
        Assert.Empty(await Accounts(_alice).ListAsync(default));
    }

    [Fact]
    public async Task Other_owner_sees_nothing_and_cannot_borrow_accounts()
    {
        var account = await Accounts(_alice).CreateAsync(Account(), default);
        var fee = await Fees(_alice).CreateAsync(_house, Fee("Wifi"), default);

        Assert.Empty(await Accounts(_bob).ListAsync(default));
        var actions = new Func<Task>[]
        {
            () => Accounts(_bob).UpdateAsync(account.Id, Account(), default),
            () => Accounts(_bob).DeleteAsync(account.Id, default),
            () => Pricing(_bob).GetAsync(_house, default),
            () => Pricing(_bob).SaveAsync(_house, Request("2026-12-01", 1), default),
            () => Fees(_bob).ListAsync(_house, default),
            () => Fees(_bob).CreateAsync(_house, Fee("Rác"), default),
            () => Fees(_bob).UpdateAsync(fee.Id, Fee("Rác"), default),
            () => Fees(_bob).DeleteAsync(fee.Id, default),
        };
        foreach (var action in actions)
            Assert.Equal(ErrorKind.NotFound, (await Assert.ThrowsAsync<AppException>(action)).Kind);

        // Bob không gán được tài khoản của Alice cho nhà của mình.
        var bobHouse = Guid.NewGuid();
        using (var db = Db(_bob))
        {
            db.Properties.Add(new Property
            {
                Id = bobHouse, OwnerId = _bob, Name = "B", Province = "Hà Nội", Ward = "x", AddressLine = "1",
            });
            db.SaveChanges();
        }
        var request = Request("2026-12-01", 1);
        request.BankAccountId = account.Id;
        var borrow = await Assert.ThrowsAsync<AppException>(
            () => Pricing(_bob).SaveAsync(bobHouse, request, default));
        Assert.Equal("bank_account_not_found", borrow.Code);
    }

    [Fact]
    public async Task Fee_name_is_unique_per_property()
    {
        var wifi = await Fees(_alice).CreateAsync(_house, Fee("Wifi"), default);

        var duplicate = await Assert.ThrowsAsync<AppException>(
            () => Fees(_alice).CreateAsync(_house, Fee(" wifi "), default));
        Assert.Equal("service_fee_name_taken", duplicate.Code);

        await Fees(_alice).UpdateAsync(wifi.Id, Fee("Wifi"), default);
        await Fees(_alice).DeleteAsync(wifi.Id, default);
        Assert.Empty(await Fees(_alice).ListAsync(_house, default));
    }

    // ---- Hỗ trợ ----

    private AppDbContext Db(Guid userId) => new(
        new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).UseSnakeCaseNamingConvention().Options,
        new FakeUser(userId));

    // Mỗi lần gọi dùng một DbContext mới, giống mỗi request.
    private PricingService Pricing(Guid userId)
    {
        var db = Db(userId);
        return new PricingService(new PricingRepository(db), new PropertyRepository(db),
            new BankAccountRepository(db), db, TimeProvider.System);
    }

    private BankAccountService Accounts(Guid userId)
    {
        var db = Db(userId);
        return new BankAccountService(new BankAccountRepository(db), db, new FakeUser(userId));
    }

    private ServiceFeeService Fees(Guid userId)
    {
        var db = Db(userId);
        return new ServiceFeeService(new ServiceFeeRepository(db), new PropertyRepository(db), db);
    }

    private static PricingRequest Request(string month, long price) => new()
    {
        EffectiveFrom = DateOnly.Parse(month), ElectricityMode = ElectricityMode.Flat, ElectricityPrice = price,
        WaterMode = WaterMode.PerCubicMeter, WaterPrice = 18000, InvoiceDueDay = 5,
    };

    private static BankAccountRequest Account() => new()
    {
        BankBin = "970436", BankName = "Vietcombank", AccountNumber = "0123456789", AccountName = "Nguyen Van An",
    };

    private static ServiceFeeRequest Fee(string name) => new() { Name = name, FeeType = FeeType.PerRoom, Amount = 100000 };

    private static User Owner(Guid id, string email) => new()
    {
        Id = id, Email = email, PasswordHash = "x", SecurityStamp = "x", FullName = "Chủ trọ",
    };
}
