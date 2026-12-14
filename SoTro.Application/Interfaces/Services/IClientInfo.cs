namespace SoTro.Application.Interfaces.Services;

/// <summary>Thiết bị đang gọi request hiện tại.</summary>
public interface IClientInfo
{
    /// <summary>Header User-Agent. Null nếu không có.</summary>
    string? UserAgent { get; }
}
