using Microsoft.AspNetCore.Mvc.ApplicationModels;

namespace SoTro.Api.Controllers.Base;

/// <summary>
/// Đặt giá trị cho [controller] trong đường dẫn. Mặc định ASP.NET lấy tên class
/// (ServiceFees), còn API dùng dạng gạch nối (service-fees).
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class ResourceNameAttribute(string name) : Attribute, IControllerModelConvention
{
    // ASP.NET gọi hàm này một lần lúc khởi động.
    public void Apply(ControllerModel controller) => controller.ControllerName = name;
}
