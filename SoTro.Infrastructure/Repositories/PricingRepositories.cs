using Microsoft.EntityFrameworkCore;
using SoTro.Application.Interfaces.Repositories;
using SoTro.Domain.Entities;
using SoTro.Infrastructure.Data;

namespace SoTro.Infrastructure.Repositories;

/// <summary>Truy vấn tài khoản nhận tiền.</summary>
public class BankAccountRepository(AppDbContext db) : BaseRepository<BankAccount>(db), IBankAccountRepository
{
    // Xếp theo ngân hàng rồi số tài khoản.
    public override Task<List<BankAccount>> ListAsync(CancellationToken ct) =>
        Query.AsNoTracking()
            .OrderBy(account => account.BankName).ThenBy(account => account.AccountNumber)
            .ToListAsync(ct);

    public Task<bool> ExistsAsync(string bankBin, string accountNumber, Guid exceptId, CancellationToken ct) =>
        Query.AnyAsync(account =>
            account.Id != exceptId && account.BankBin == bankBin && account.AccountNumber == accountNumber, ct);

    public Task<bool> IsInUseAsync(Guid id, CancellationToken ct) =>
        Db.Properties.AnyAsync(property => property.BankAccountId == id, ct);
}

/// <summary>Truy vấn phí dịch vụ.</summary>
public class ServiceFeeRepository(AppDbContext db) : BaseRepository<ServiceFee>(db), IServiceFeeRepository
{
    public Task<List<ServiceFee>> ListByPropertyAsync(Guid propertyId, CancellationToken ct) =>
        Query.AsNoTracking()
            .Where(fee => fee.PropertyId == propertyId)
            .OrderBy(fee => fee.Name)
            .ToListAsync(ct);

    // So sánh chữ thường để "Wifi" và "wifi" là trùng.
    public Task<bool> NameExistsAsync(Guid propertyId, string name, Guid exceptId, CancellationToken ct)
    {
        var lowered = name.ToLower();
        return Query.AnyAsync(
            fee => fee.PropertyId == propertyId && fee.Id != exceptId && fee.Name.ToLower() == lowered, ct);
    }
}

/// <summary>Truy vấn cấu hình giá và biểu giá điện.</summary>
public class PricingRepository(AppDbContext db) : IPricingRepository
{
    public Task<PricingConfig?> GetLatestAsync(Guid propertyId, CancellationToken ct) =>
        db.PricingConfigs
            .Where(config => config.PropertyId == propertyId)
            .OrderByDescending(config => config.EffectiveFrom)
            .FirstOrDefaultAsync(ct);

    public Task<PricingConfig?> GetEffectiveAsync(Guid propertyId, DateOnly period, CancellationToken ct) =>
        db.PricingConfigs.AsNoTracking()
            .Where(config => config.PropertyId == propertyId && config.EffectiveFrom <= period)
            .OrderByDescending(config => config.EffectiveFrom)
            .FirstOrDefaultAsync(ct);

    public Task<TariffSchedule?> GetTariffAsync(DateOnly date, CancellationToken ct) =>
        db.TariffSchedules.AsNoTracking()
            .Include(schedule => schedule.Tiers)
            .Where(schedule => schedule.EffectiveFrom <= date)
            .OrderByDescending(schedule => schedule.EffectiveFrom)
            .FirstOrDefaultAsync(ct);

    public void Add(PricingConfig config) => db.PricingConfigs.Add(config);
}
