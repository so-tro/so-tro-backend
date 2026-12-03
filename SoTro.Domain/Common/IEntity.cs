namespace SoTro.Domain.Common;

/// <summary>Entity có khóa chính Id, để dùng được repository và service CRUD chung.</summary>
public interface IEntity
{
    /// <summary>Khóa chính.</summary>
    Guid Id { get; }
}
