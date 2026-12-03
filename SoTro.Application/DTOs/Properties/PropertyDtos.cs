using System.ComponentModel.DataAnnotations;

namespace SoTro.Application.DTOs.Properties;

/// <summary>Dữ liệu tạo hoặc sửa nhà trọ. Không có chủ sở hữu: backend lấy từ phiên đăng nhập.</summary>
public class PropertyRequest
{
    /// <summary>Tên nhà trọ.</summary>
    [Required, MaxLength(100)]
    public string Name { get; set; } = "";

    /// <summary>Tỉnh hoặc thành phố.</summary>
    [Required, MaxLength(100)]
    public string Province { get; set; } = "";

    /// <summary>Phường hoặc xã.</summary>
    [Required, MaxLength(100)]
    public string Ward { get; set; } = "";

    /// <summary>Số nhà, ngõ, đường.</summary>
    [Required, MaxLength(200)]
    public string AddressLine { get; set; } = "";
}

/// <summary>Nhà trọ trả về cho client.</summary>
public record PropertyDto(
    Guid Id, string Name, string Province, string Ward, string AddressLine, int RoomCount, int OccupiedCount);
