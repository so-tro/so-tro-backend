using SoTro.Application.DTOs.Pricing;

namespace SoTro.Application.Interfaces.Services;

/// <summary>Quản lý tài khoản nhận tiền.</summary>
public interface IBankAccountService : ICrudService<BankAccountRequest, BankAccountDto>;

/// <summary>Quản lý phí dịch vụ.</summary>
public interface IServiceFeeService : IPropertyChildService<ServiceFeeRequest, ServiceFeeDto>
{
    /// <summary>Thêm phí cho nhà.</summary>
    Task<ServiceFeeDto> CreateAsync(Guid propertyId, ServiceFeeRequest request, CancellationToken ct);
}

/// <summary>Cách tính tiền điện nước của từng nhà.</summary>
public interface IPricingService
{
    /// <summary>Cấu hình mới nhất của nhà, kèm biểu giá điện hiện hành.</summary>
    Task<PricingDto> GetAsync(Guid propertyId, CancellationToken ct);

    /// <summary>Lưu cấu hình cho một kỳ.</summary>
    Task<PricingDto> SaveAsync(Guid propertyId, PricingRequest request, CancellationToken ct);
}
