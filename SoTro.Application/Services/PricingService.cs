using SoTro.Application.DTOs.Pricing;
using SoTro.Application.Interfaces.Repositories;
using SoTro.Application.Interfaces.Services;
using SoTro.Domain.Entities;
using SoTro.Domain.Enums;
using SoTro.Domain.Exceptions;

namespace SoTro.Application.Services;

/// <summary>Cách tính tiền điện nước. Mỗi kỳ hiệu lực một bản, nên không dùng CrudService.</summary>
public class PricingService(
    IPricingRepository pricing,
    IPropertyRepository properties,
    IBankAccountRepository accounts,
    IUnitOfWork unitOfWork,
    TimeProvider clock) : IPricingService
{
    // ---- Đọc ----

    // Biểu giá lấy theo kỳ đang cấu hình, chưa cấu hình thì theo hôm nay.
    public async Task<PricingDto> GetAsync(Guid propertyId, CancellationToken ct)
    {
        var property = await FindPropertyAsync(propertyId, ct);
        var config = await pricing.GetLatestAsync(propertyId, ct);
        return await ToDtoAsync(property, config, ct);
    }

    // ---- Lưu ----

    // Cùng kỳ thì sửa bản đang có, kỳ sau thì thêm bản mới để giữ giá cũ.
    public async Task<PricingDto> SaveAsync(Guid propertyId, PricingRequest request, CancellationToken ct)
    {
        var property = await FindPropertyAsync(propertyId, ct);
        var month = new DateOnly(request.EffectiveFrom!.Value.Year, request.EffectiveFrom.Value.Month, 1);

        if (request.BankAccountId is { } accountId && await accounts.GetByIdAsync(accountId, ct) is null)
            throw new AppException(ErrorKind.Validation, "bank_account_not_found", "Tài khoản ngân hàng không hợp lệ.");
        if (request.ElectricityMode == ElectricityMode.Flat && request.ElectricityPrice == 0)
            throw new AppException(ErrorKind.Validation, "electricity_price_required", "Nhập đơn giá điện.");

        var config = await pricing.GetLatestAsync(propertyId, ct);
        if (config is not null && month < config.EffectiveFrom)
            throw new AppException(ErrorKind.Validation, "effective_month_too_early",
                $"Đã có giá áp dụng từ kỳ {config.EffectiveFrom:MM/yyyy}. Chọn từ kỳ đó trở đi.");

        if (config is null || month > config.EffectiveFrom)
        {
            config = new PricingConfig
            {
                Id = Guid.NewGuid(),
                OwnerId = property.OwnerId,
                PropertyId = property.Id,
                EffectiveFrom = month,
            };
            pricing.Add(config);
        }

        config.ElectricityMode = request.ElectricityMode;
        config.ElectricityPrice = request.ElectricityPrice;
        config.VatPercent = request.VatPercent;
        config.WaterMode = request.WaterMode;
        config.WaterPrice = request.WaterPrice;
        config.WaterMinimum = request.WaterMode == WaterMode.PerCubicMeter ? request.WaterMinimum : 0;
        config.InvoiceDueDay = request.InvoiceDueDay;
        config.RoundToThousand = request.RoundToThousand;
        property.BankAccountId = request.BankAccountId;

        await unitOfWork.SaveChangesAsync(ct);
        return await ToDtoAsync(property, config, ct);
    }

    // ---- Hỗ trợ ----

    private async Task<Property> FindPropertyAsync(Guid id, CancellationToken ct) =>
        await properties.GetByIdAsync(id, ct)
            ?? throw new AppException(ErrorKind.NotFound, "property_not_found", "Không tìm thấy nhà trọ.");

    private async Task<PricingDto> ToDtoAsync(Property property, PricingConfig? config, CancellationToken ct)
    {
        var date = config?.EffectiveFrom ?? DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        var tariff = await pricing.GetTariffAsync(date, ct);

        return new PricingDto(
            config is null
                ? null
                : new PricingConfigDto(config.EffectiveFrom, config.ElectricityMode, config.ElectricityPrice,
                    config.VatPercent, config.WaterMode, config.WaterPrice, config.WaterMinimum,
                    config.InvoiceDueDay, config.RoundToThousand),
            property.BankAccountId,
            tariff is null
                ? null
                : new TariffDto(tariff.Name, tariff.EffectiveFrom, tariff.Tiers
                    .OrderBy(tier => tier.TierNo)
                    .Select(tier => new TariffTierDto(tier.TierNo, tier.UpToKwh, tier.UnitPrice))
                    .ToList()));
    }
}
