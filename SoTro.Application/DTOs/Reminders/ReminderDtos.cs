using System.ComponentModel.DataAnnotations;
using SoTro.Domain.Enums;

namespace SoTro.Application.DTOs.Reminders;

/// <summary>Một phòng còn nợ cần nhắc, kèm thông tin để soạn tin và lần nhắc gần nhất.</summary>
public record ReminderDto(
    Guid InvoiceId,
    string RoomCode,
    string TenantName,
    string? Phone,
    long Amount,
    DateOnly Period,
    DateOnly DueDate,
    int DaysOverdue,
    string? InvoiceCode,
    string? PublicToken,
    int RemindCount,
    DateTimeOffset? LastRemindedAt,
    ReminderChannel? LastChannel);

/// <summary>Các phòng còn nợ của một nhà, nợ lớn đứng trước.</summary>
public record ReminderListDto(long Total, IReadOnlyList<ReminderDto> Reminders);

/// <summary>Ghi nhận một lần nhắc.</summary>
public class ReminderRequest
{
    /// <summary>Kênh đã dùng.</summary>
    public ReminderChannel Channel { get; set; }

    /// <summary>Nội dung tin.</summary>
    [Required(AllowEmptyStrings = false, ErrorMessage = "Nội dung tin là bắt buộc."), MaxLength(1000)]
    public string Message { get; set; } = "";
}

/// <summary>Lần nhắc vừa ghi.</summary>
public record ReminderLogDto(Guid Id, ReminderChannel Channel, DateTimeOffset SentAt);
