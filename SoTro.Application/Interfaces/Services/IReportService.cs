using SoTro.Application.DTOs.Reports;

namespace SoTro.Application.Interfaces.Services;

/// <summary>Số liệu tổng hợp, chỉ đọc.</summary>
public interface IReportService
{
    /// <summary>Báo cáo của nhà tính đến một kỳ.</summary>
    Task<ReportDto> GetAsync(Guid propertyId, DateOnly period, CancellationToken ct);
}
