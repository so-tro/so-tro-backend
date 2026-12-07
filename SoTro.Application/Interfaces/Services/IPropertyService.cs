using SoTro.Application.DTOs.Properties;

namespace SoTro.Application.Interfaces.Services;

/// <summary>Quản lý nhà trọ của chủ trọ đang đăng nhập.</summary>
public interface IPropertyService : ICrudService<PropertyRequest, PropertyDto>;
