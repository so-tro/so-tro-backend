using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SoTro.Application.Interfaces.Services;
using SoTro.Application.Services;

namespace SoTro.Application;

/// <summary>Đăng ký các thành phần của tầng Application.</summary>
public static class DependencyInjection
{
    /// <summary>Đăng ký service nghiệp vụ.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IPropertyService, PropertyService>();
        services.AddScoped<IRoomService, RoomService>();
        services.AddScoped<IBankAccountService, BankAccountService>();
        services.AddScoped<IServiceFeeService, ServiceFeeService>();
        services.AddScoped<IPricingService, PricingService>();
        services.AddScoped<IReadingService, ReadingService>();
        services.AddScoped<IInvoiceService, InvoiceService>();
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<ICheckoutService, CheckoutService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IAdminService, AdminService>();
        services.AddScoped<BankReconciler>();
        services.AddScoped<IBankFeedService, BankFeedService>();
        services.AddScoped<IBankWebhookService, BankWebhookService>();
        services.AddScoped<AdminSeeder>();
        return services;
    }
}
