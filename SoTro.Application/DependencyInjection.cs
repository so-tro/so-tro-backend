using Microsoft.Extensions.DependencyInjection;

namespace SoTro.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Đăng ký các service của tầng Application tại đây.
        return services;
    }
}
