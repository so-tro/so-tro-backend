using SoTro.Domain.Entities;

namespace SoTro.Application.Interfaces.Repositories;

/// <summary>Truy vấn tài khoản nhận tiền của chủ trọ đang đăng nhập.</summary>
public interface IBankAccountRepository : IRepository<BankAccount>
{
    /// <summary>Đã có tài khoản cùng ngân hàng và số tài khoản chưa, bỏ qua exceptId.</summary>
    Task<bool> ExistsAsync(string bankBin, string accountNumber, Guid exceptId, CancellationToken ct);

    /// <summary>Có nhà trọ nào đang nhận tiền vào tài khoản này không.</summary>
    Task<bool> IsInUseAsync(Guid id, CancellationToken ct);
}

/// <summary>Truy vấn phí dịch vụ.</summary>
public interface IServiceFeeRepository : IRepository<ServiceFee>
{
    /// <summary>Phí dịch vụ của một nhà, xếp theo tên.</summary>
    Task<List<ServiceFee>> ListByPropertyAsync(Guid propertyId, CancellationToken ct);

    /// <summary>Nhà đã có khoản phí tên này chưa, bỏ qua exceptId.</summary>
    Task<bool> NameExistsAsync(Guid propertyId, string name, Guid exceptId, CancellationToken ct);
}

/// <summary>Truy vấn cấu hình giá và biểu giá điện.</summary>
public interface IPricingRepository
{
    /// <summary>Cấu hình có kỳ áp dụng mới nhất của nhà, để sửa. Null nếu chưa có.</summary>
    Task<PricingConfig?> GetLatestAsync(Guid propertyId, CancellationToken ct);

    /// <summary>Cấu hình đang áp dụng cho kỳ cho trước. Null nếu kỳ đó chưa có giá.</summary>
    Task<PricingConfig?> GetEffectiveAsync(Guid propertyId, DateOnly period, CancellationToken ct);

    /// <summary>Biểu giá điện đang hiệu lực tại ngày cho trước, kèm các bậc.</summary>
    Task<TariffSchedule?> GetTariffAsync(DateOnly date, CancellationToken ct);

    /// <summary>Thêm cấu hình (chưa lưu).</summary>
    void Add(PricingConfig config);
}
