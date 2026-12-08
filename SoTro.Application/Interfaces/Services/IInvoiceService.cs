using SoTro.Application.DTOs.Invoices;

namespace SoTro.Application.Interfaces.Services;

/// <summary>Lập, phát hành và hủy hóa đơn.</summary>
public interface IInvoiceService
{
    /// <summary>Hóa đơn của nhà trong kỳ.</summary>
    Task<InvoiceListDto> ListAsync(Guid propertyId, DateOnly period, CancellationToken ct);

    /// <summary>Tạo nháp cho phòng đủ số và tính lại các nháp đang có.</summary>
    Task<InvoiceListDto> GenerateAsync(Guid propertyId, DateOnly period, CancellationToken ct);

    /// <summary>Tạo hoặc cập nhật nháp của riêng một phòng. Null khi phòng chưa tính được tiền.</summary>
    Task<Guid?> GenerateForRoomAsync(Guid propertyId, Guid roomId, DateOnly period, CancellationToken ct);

    /// <summary>Phát hành mọi nháp của kỳ. Có nháp lệch số liệu thì không phát hành cái nào.</summary>
    Task<InvoiceListDto> IssueAllAsync(Guid propertyId, DateOnly period, CancellationToken ct);

    /// <summary>Chi tiết một hóa đơn.</summary>
    Task<InvoiceDto> GetAsync(Guid id, CancellationToken ct);

    /// <summary>Phát hành một nháp.</summary>
    Task<InvoiceDto> IssueAsync(Guid id, CancellationToken ct);

    /// <summary>Hủy hóa đơn đã phát hành, mở lại để lập mới.</summary>
    Task<InvoiceDto> VoidAsync(Guid id, VoidRequest request, CancellationToken ct);

    /// <summary>Thêm khoản tay vào nháp.</summary>
    Task<InvoiceDto> AddAdjustmentAsync(Guid id, AdjustmentRequest request, CancellationToken ct);

    /// <summary>Bỏ khoản thêm tay khỏi nháp.</summary>
    Task<InvoiceDto> RemoveAdjustmentAsync(Guid id, Guid lineId, CancellationToken ct);

    /// <summary>Xóa nháp.</summary>
    Task DeleteDraftAsync(Guid id, CancellationToken ct);

    /// <summary>Hóa đơn cho người thuê xem qua link.</summary>
    Task<PublicInvoiceDto> GetPublicAsync(string token, CancellationToken ct);
}
