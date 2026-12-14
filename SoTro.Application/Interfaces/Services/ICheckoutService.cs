using SoTro.Application.DTOs.Rooms;

namespace SoTro.Application.Interfaces.Services;

/// <summary>Trả phòng: chốt số cuối, lập hóa đơn cuối, trừ cọc, kết thúc đợt thuê.</summary>
public interface ICheckoutService
{
    /// <summary>Tính thử kết quả, không lưu gì.</summary>
    Task<CheckoutResultDto> PreviewAsync(Guid tenantId, CheckoutRequest request, CancellationToken ct);

    /// <summary>Trả phòng. Lỗi ở bước nào thì không bước nào được lưu.</summary>
    Task<CheckoutResultDto> CheckoutAsync(Guid tenantId, CheckoutRequest request, CancellationToken ct);
}
