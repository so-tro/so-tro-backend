using Microsoft.EntityFrameworkCore;
using SoTro.Application.Interfaces.Repositories;
using SoTro.Domain.Entities;
using SoTro.Infrastructure.Data;

namespace SoTro.Infrastructure.Repositories;

/// <summary>Truy vấn nhà trọ. Việc lọc theo chủ trọ do query filter trong AppDbContext đảm nhận.</summary>
public class PropertyRepository(AppDbContext db) : BaseRepository<Property>(db), IPropertyRepository
{
    /// <summary>Danh sách nhà trọ, xếp theo tên.</summary>
    public override Task<List<Property>> ListAsync(CancellationToken ct) =>
        Query.AsNoTracking().OrderBy(property => property.Name).ToListAsync(ct);

    // So sánh chữ thường để "Hoa Sen" và "hoa sen" là trùng.
    public Task<bool> NameExistsAsync(string name, Guid? exceptId, CancellationToken ct)
    {
        var lowered = name.ToLower();
        return Query.AnyAsync(property => property.Id != exceptId && property.Name.ToLower() == lowered, ct);
    }
}
