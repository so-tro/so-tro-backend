using SoTro.Domain.Common;

namespace SoTro.Domain.Entities;

/// <summary>Tài khoản ngân hàng nhận tiền của chủ trọ.</summary>
public class BankAccount : AuditableEntity, IEntity
{
    /// <summary>Khóa chính.</summary>
    public Guid Id { get; set; }

    /// <summary>Chủ trọ sở hữu.</summary>
    public Guid OwnerId { get; set; }

    /// <summary>Mã BIN của ngân hàng, dùng sinh VietQR.</summary>
    public string BankBin { get; set; } = null!;

    /// <summary>Tên ngân hàng.</summary>
    public string BankName { get; set; } = null!;

    /// <summary>Số tài khoản.</summary>
    public string AccountNumber { get; set; } = null!;

    /// <summary>Tên chủ tài khoản, viết hoa.</summary>
    public string AccountName { get; set; } = null!;
}
