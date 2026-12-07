using SoTro.Application.DTOs.Readings;

namespace SoTro.Application.Interfaces.Services;

/// <summary>Chốt số điện nước.</summary>
public interface IReadingService
{
    /// <summary>Bảng chốt số của nhà trong kỳ chứa ngày period.</summary>
    Task<ReadingSheetDto> GetSheetAsync(Guid propertyId, DateOnly period, CancellationToken ct);

    /// <summary>Lưu số đã nhập. Một dòng lỗi thì không lưu dòng nào.</summary>
    Task<ReadingSheetDto> SaveAsync(Guid propertyId, SaveReadingsRequest request, CancellationToken ct);
}
