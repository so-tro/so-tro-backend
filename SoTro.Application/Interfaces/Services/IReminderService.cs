using SoTro.Application.DTOs.Reminders;

namespace SoTro.Application.Interfaces.Services;

/// <summary>Nhắc nợ khách thuê. Chủ trọ tự gửi (Zalo, SMS), hệ thống chỉ soạn sẵn và ghi lại.</summary>
public interface IReminderService
{
    /// <summary>Các phòng còn nợ của nhà, kèm lần nhắc gần nhất.</summary>
    Task<ReminderListDto> ListAsync(Guid propertyId, CancellationToken ct);

    /// <summary>Ghi nhận đã nhắc một hóa đơn còn nợ.</summary>
    Task<ReminderLogDto> LogAsync(Guid invoiceId, ReminderRequest request, CancellationToken ct);
}
