namespace SoTro.Domain.Enums;

/// <summary>Cách tính tiền điện.</summary>
public enum ElectricityMode
{
    /// <summary>Một đơn giá cho mọi kWh</summary>
    Flat,
    /// <summary>Bậc thang theo biểu giá EVN</summary>
    Tiered,
}

/// <summary>Cách tính tiền nước.</summary>
public enum WaterMode
{
    /// <summary>Theo số m³</summary>
    PerCubicMeter,
    /// <summary>Theo số người ở</summary>
    PerPerson,
    /// <summary>Cố định theo phòng</summary>
    PerRoom,
}

/// <summary>Cách tính phí dịch vụ.</summary>
public enum FeeType
{
    /// <summary>Theo phòng</summary>
    PerRoom,
    /// <summary>Theo người</summary>
    PerPerson,
    /// <summary>Theo xe</summary>
    PerVehicle,
}
