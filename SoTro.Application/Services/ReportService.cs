using SoTro.Application.DTOs.Reports;
using SoTro.Application.Interfaces.Repositories;
using SoTro.Application.Interfaces.Services;
using SoTro.Domain.Billing;
using SoTro.Domain.Enums;
using SoTro.Domain.Exceptions;

namespace SoTro.Application.Services;

/// <summary>Tổng hợp từ hóa đơn đã phát hành, các lần thu và số điện nước.</summary>
public class ReportService(
    IInvoiceRepository invoices,
    IMeterReadingRepository readings,
    IPropertyRepository properties) : IReportService
{
    // Số kỳ hiển thị trong bảng theo tháng.
    private const int Months = 6;

    public async Task<ReportDto> GetAsync(Guid propertyId, DateOnly period, CancellationToken ct)
    {
        _ = await properties.GetByIdAsync(propertyId, ct)
            ?? throw new AppException(ErrorKind.NotFound, "property_not_found", "Không tìm thấy nhà trọ.");

        var month = new DateOnly(period.Year, period.Month, 1);
        var issued = await invoices.ListIssuedInvoicesAsync(propertyId, ct);
        var meters = await readings.ListByPropertyAsync(propertyId, ct);
        var collections = Collections.Allocate(issued);

        // ---- Từng kỳ ----
        var months = Enumerable.Range(1 - Months, Months).Select(offset =>
        {
            var current = month.AddMonths(offset);
            var items = collections.Where(item => item.Invoice.Period == current).ToList();
            var billed = items.Sum(item => item.Charge);
            var collected = items.Sum(item => item.Collected);
            decimal Used(MeterKind kind) => meters
                .Where(reading => reading.Period == current && reading.Kind == kind)
                .Sum(reading => reading.Consumption);

            return new MonthReportDto(
                current, items.Count, items.Count(item => item.Collected >= item.Charge), billed, collected,
                billed - collected, Used(MeterKind.Electricity), Used(MeterKind.Water));
        }).ToList();

        // ---- Tiền nhận trong tháng ----
        var received = issued
            .SelectMany(invoice => invoice.Payments)
            .Where(payment => payment.VoidedAt is null
                && payment.PaidOn >= month && payment.PaidOn < month.AddMonths(1))
            .ToList();
        long Sum(PaymentMethod method) => received.Where(item => item.Method == method).Sum(item => item.Amount);

        return new ReportDto(month, months,
            new MoneyInDto(Sum(PaymentMethod.Cash), Sum(PaymentMethod.BankTransfer), Sum(PaymentMethod.Deposit)));
    }
}
