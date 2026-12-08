using SoTro.Application.DTOs.Invoices;

namespace SoTro.Application.Interfaces.Services;

/// <summary>Thu tiền và công nợ.</summary>
public interface IPaymentService
{
    /// <summary>Ghi một lần thu. Trả dư được, phần dư chuyển sang kỳ sau.</summary>
    Task<InvoiceDto> AddAsync(Guid invoiceId, PaymentRequest request, CancellationToken ct);

    /// <summary>Hủy một lần thu ghi sai, vẫn giữ làm lịch sử.</summary>
    Task<InvoiceDto> VoidAsync(Guid invoiceId, Guid paymentId, VoidRequest request, CancellationToken ct);

    /// <summary>Các phòng còn nợ của nhà.</summary>
    Task<DebtListDto> ListDebtsAsync(Guid propertyId, CancellationToken ct);
}
