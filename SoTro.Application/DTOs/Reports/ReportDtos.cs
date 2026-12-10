namespace SoTro.Application.DTOs.Reports;

/// <summary>
/// Một kỳ. Billed: tiền phát sinh, không gồm nợ cũ chuyển sang. Collected: đã thu cho kỳ đó.
/// PaidInvoices: số hóa đơn đã thu đủ tiền kỳ của nó. Electricity (kWh), Water (m³): tiêu thụ đã chốt.
/// </summary>
public record MonthReportDto(
    DateOnly Period, int Invoices, int PaidInvoices, long Billed, long Collected, long Outstanding,
    decimal Electricity, decimal Water);

/// <summary>Tiền nhận được trong tháng theo ngày thu, bất kể trả cho kỳ nào.</summary>
public record MoneyInDto(long Cash, long BankTransfer, long Deposit);

/// <summary>Báo cáo của một nhà: kỳ đang chọn đứng cuối Months, trước đó là 5 kỳ liền trước.</summary>
public record ReportDto(DateOnly Period, IReadOnlyList<MonthReportDto> Months, MoneyInDto Received);
