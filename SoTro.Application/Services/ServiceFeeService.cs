using SoTro.Application.DTOs.Pricing;
using SoTro.Application.Interfaces.Repositories;
using SoTro.Application.Interfaces.Services;
using SoTro.Domain.Entities;
using SoTro.Domain.Exceptions;

namespace SoTro.Application.Services;

/// <summary>Quản lý phí dịch vụ của từng nhà.</summary>
public class ServiceFeeService(
    IServiceFeeRepository fees,
    IPropertyRepository properties,
    IUnitOfWork unitOfWork)
    : CrudService<ServiceFee, ServiceFeeRequest, ServiceFeeDto>(fees, unitOfWork), IServiceFeeService
{
    // ---- Theo nhà ----

    // Kiểm tra nhà trước, để nhà của người khác trả 404.
    public async Task<IReadOnlyList<ServiceFeeDto>> ListAsync(Guid propertyId, CancellationToken ct)
    {
        await FindPropertyAsync(propertyId, ct);
        return await ToDtosAsync(await fees.ListByPropertyAsync(propertyId, ct), ct);
    }

    // Phí mới thuộc về chủ của nhà trọ.
    public async Task<ServiceFeeDto> CreateAsync(Guid propertyId, ServiceFeeRequest request, CancellationToken ct)
    {
        var property = await FindPropertyAsync(propertyId, ct);
        var fee = new ServiceFee { Id = Guid.NewGuid(), OwnerId = property.OwnerId, PropertyId = property.Id };
        return await CreateAsync(fee, request, ct);
    }

    // ---- Phần riêng của CRUD ----

    protected override AppException NotFound() =>
        new(ErrorKind.NotFound, "service_fee_not_found", "Không tìm thấy khoản phí.");

    // Tên không trùng trong cùng một nhà.
    protected override async Task ApplyAsync(ServiceFee fee, ServiceFeeRequest request, CancellationToken ct)
    {
        var name = request.Name.Trim();
        if (await fees.NameExistsAsync(fee.PropertyId, name, fee.Id, ct))
            throw new AppException(ErrorKind.Conflict, "service_fee_name_taken", "Nhà này đã có khoản phí tên đó.");

        fee.Name = name;
        fee.FeeType = request.FeeType;
        fee.Amount = request.Amount;
    }

    protected override Task<IReadOnlyList<ServiceFeeDto>> ToDtosAsync(
        IReadOnlyList<ServiceFee> entities, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<ServiceFeeDto>>(
            entities.Select(fee => new ServiceFeeDto(fee.Id, fee.Name, fee.FeeType, fee.Amount)).ToList());

    private async Task<Property> FindPropertyAsync(Guid id, CancellationToken ct) =>
        await properties.GetByIdAsync(id, ct)
            ?? throw new AppException(ErrorKind.NotFound, "property_not_found", "Không tìm thấy nhà trọ.");
}
