using SoTro.Domain.Common;

namespace SoTro.Domain.Entities;

/// <summary>Nhà trọ. Một chủ trọ có nhiều nhà trọ.</summary>
public class Property : AuditableEntity, IEntity
{
    /// <summary>Khóa chính.</summary>
    public Guid Id { get; set; }

    /// <summary>Chủ trọ sở hữu.</summary>
    public Guid OwnerId { get; set; }

    /// <summary>Tên do chủ trọ tự đặt, không trùng trong cùng một chủ trọ.</summary>
    public string Name { get; set; } = null!;

    /// <summary>Tỉnh hoặc thành phố.</summary>
    public string Province { get; set; } = null!;

    /// <summary>Phường hoặc xã.</summary>
    public string Ward { get; set; } = null!;

    /// <summary>Số nhà, ngõ, đường.</summary>
    public string AddressLine { get; set; } = null!;

    /// <summary>Tài khoản nhận tiền của nhà này. Null là chưa chọn.</summary>
    public Guid? BankAccountId { get; set; }

    /// <summary>Tài khoản nhận tiền của nhà này.</summary>
    public BankAccount? BankAccount { get; set; }

    /// <summary>Chủ trọ sở hữu.</summary>
    public User Owner { get; set; } = null!;
}
