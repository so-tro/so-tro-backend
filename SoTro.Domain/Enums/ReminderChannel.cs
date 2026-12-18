namespace SoTro.Domain.Enums;

/// <summary>Kênh chủ trọ dùng để nhắc nợ khách.</summary>
public enum ReminderChannel
{
    /// <summary>Mở Zalo của khách để gửi</summary>
    Zalo,
    /// <summary>Mở ứng dụng tin nhắn SMS</summary>
    Sms,
    /// <summary>Chép nội dung để gửi nơi khác</summary>
    Copy,
}
