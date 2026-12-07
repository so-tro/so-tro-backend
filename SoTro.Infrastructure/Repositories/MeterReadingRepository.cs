using Microsoft.EntityFrameworkCore;
using SoTro.Application.Interfaces.Repositories;
using SoTro.Domain.Entities;
using SoTro.Infrastructure.Data;

namespace SoTro.Infrastructure.Repositories;

/// <summary>Truy vấn chỉ số đồng hồ. Việc lọc theo chủ trọ do query filter đảm nhận.</summary>
public class MeterReadingRepository(AppDbContext db) : IMeterReadingRepository
{
    public Task<List<MeterReading>> ListByPropertyAsync(Guid propertyId, CancellationToken ct) =>
        db.MeterReadings.Where(reading => reading.Room.PropertyId == propertyId).ToListAsync(ct);

    public void Add(MeterReading reading) => db.MeterReadings.Add(reading);
}
