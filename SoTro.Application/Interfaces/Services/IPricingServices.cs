using SoTro.Application.DTOs.Pricing;

namespace SoTro.Application.Interfaces.Services;

/// <summary>Quản lý tài khoản nhận tiền.</summary>
public interface IBankAccountService
{
    /// <summary>Danh sách tài khoản.</summary>
    Task<IReadOnlyList<BankAccountDto>> ListAsync(CancellationToken ct);

    /// <summary>Thêm tài khoản.</summary>
    Task<BankAccountDto> CreateAsync(BankAccountRequest request, CancellationToken ct);

    /// <summary>Sửa tài khoản.</summary>
    Task<BankAccountDto> UpdateAsync(Guid id, BankAccountRequest request, CancellationToken ct);

    /// <summary>Xóa tài khoản không còn nhà nào dùng.</summary>
    Task DeleteAsync(Guid id, CancellationToken ct);
}

/// <summary>Quản lý phí dịch vụ.</summary>
public interface IServiceFeeService
{
    /// <summary>Phí của một nhà.</summary>
    Task<IReadOnlyList<ServiceFeeDto>> ListAsync(Guid propertyId, CancellationToken ct);

    /// <summary>Thêm phí cho nhà.</summary>
    Task<ServiceFeeDto> CreateAsync(Guid propertyId, ServiceFeeRequest request, CancellationToken ct);

    /// <summary>Sửa phí.</summary>
    Task<ServiceFeeDto> UpdateAsync(Guid id, ServiceFeeRequest request, CancellationToken ct);

    /// <summary>Xóa phí.</summary>
    Task DeleteAsync(Guid id, CancellationToken ct);
}

/// <summary>Cách tính tiền điện nước của từng nhà.</summary>
public interface IPricingService
{
    /// <summary>Cấu hình mới nhất của nhà, kèm biểu giá điện hiện hành.</summary>
    Task<PricingDto> GetAsync(Guid propertyId, CancellationToken ct);

    /// <summary>Lưu cấu hình cho một kỳ.</summary>
    Task<PricingDto> SaveAsync(Guid propertyId, PricingRequest request, CancellationToken ct);
}
