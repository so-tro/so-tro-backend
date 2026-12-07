using SoTro.Domain.Entities;

namespace SoTro.Application.Interfaces.Repositories;

/// <summary>Truy vấn chỉ số đồng hồ.</summary>
public interface IMeterReadingRepository
{
    /// <summary>Mọi chỉ số của các phòng trong nhà, mọi kỳ, để sửa được.</summary>
    Task<List<MeterReading>> ListByPropertyAsync(Guid propertyId, CancellationToken ct);

    /// <summary>Thêm chỉ số (chưa lưu).</summary>
    void Add(MeterReading reading);
}
