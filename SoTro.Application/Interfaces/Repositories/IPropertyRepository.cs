using SoTro.Domain.Entities;

namespace SoTro.Application.Interfaces.Repositories;

/// <summary>Truy vấn nhà trọ. Mọi truy vấn chỉ thấy nhà của tài khoản đang đăng nhập.</summary>
public interface IPropertyRepository : IRepository<Property>
{
    /// <summary>Đã có nhà trùng tên chưa (không phân biệt hoa thường), bỏ qua nhà có Id là exceptId.</summary>
    Task<bool> NameExistsAsync(string name, Guid? exceptId, CancellationToken ct);
}
