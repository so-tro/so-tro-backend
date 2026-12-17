using SoTro.Domain.Entities;

namespace SoTro.Application.Interfaces.Repositories;

/// <summary>Truy vấn hóa đơn.</summary>
public interface IInvoiceRepository
{
    /// <summary>Mọi hóa đơn đang phát hành của nhà, kèm các dòng và lần thu, để sửa được.</summary>
    Task<List<Invoice>> ListIssuedInvoicesAsync(Guid propertyId, CancellationToken ct);

    /// <summary>Kỳ của một hóa đơn, không lọc theo chủ trọ vì trang công khai cũng dùng.</summary>
    Task<DateOnly?> GetPeriodAsync(Guid id, CancellationToken ct);

    /// <summary>Thêm một lần thu (chưa lưu).</summary>
    void AddPayment(Payment payment);

    /// <summary>Hóa đơn của nhà trong kỳ, kèm các dòng, để sửa được.</summary>
    Task<List<Invoice>> ListAsync(Guid propertyId, DateOnly period, CancellationToken ct);

    /// <summary>Hóa đơn kèm các dòng. Null nếu không có hoặc không phải của mình.</summary>
    Task<Invoice?> GetByIdAsync(Guid id, CancellationToken ct);

    /// <summary>Tìm theo link công khai, không lọc theo chủ trọ vì người xem không đăng nhập.</summary>
    Task<Invoice?> GetByTokenAsync(string token, CancellationToken ct);

    /// <summary>Các cặp phòng và kỳ đang có hóa đơn phát hành trong nhà.</summary>
    Task<HashSet<(Guid RoomId, DateOnly Period)>> ListIssuedAsync(Guid propertyId, CancellationToken ct);

    /// <summary>Mã đã được dùng chưa, xét trên mọi chủ trọ.</summary>
    Task<bool> CodeExistsAsync(string code, CancellationToken ct);

    /// <summary>Hóa đơn theo mã, kèm các lần thu. Chỉ của chủ trọ hiện tại.</summary>
    Task<List<Invoice>> ListByCodesAsync(IReadOnlyCollection<string> codes, CancellationToken ct);

    /// <summary>Hóa đơn theo id, kèm các lần thu.</summary>
    Task<List<Invoice>> ListByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct);

    /// <summary>Hóa đơn đã phát hành, chưa chuyển nợ, từ kỳ này trở lại đây, kèm các lần thu.</summary>
    Task<List<Invoice>> ListOpenAsync(DateOnly sincePeriod, CancellationToken ct);

    /// <summary>Thêm hóa đơn kèm các dòng (chưa lưu).</summary>
    void Add(Invoice invoice);

    /// <summary>Thêm một dòng vào hóa đơn đã có (chưa lưu).</summary>
    void AddLine(InvoiceLine line);

    /// <summary>Bỏ một dòng (chưa lưu).</summary>
    void RemoveLine(Invoice invoice, InvoiceLine line);

    /// <summary>Xóa hóa đơn và các dòng (chưa lưu).</summary>
    void Remove(Invoice invoice);
}
