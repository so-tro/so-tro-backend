using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc.ActionConstraints;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using SoTro.Api.Controllers;

namespace SoTro.Tests;

/// <summary>
/// Chốt danh sách API và quyền truy cập. Controller kế thừa base nên rất dễ vô tình mở thêm API;
/// thêm hoặc bớt API có chủ ý thì sửa danh sách ở đây.
/// </summary>
public class ApiSurfaceTests
{
    // Mọi API nghiệp vụ, đều chỉ dành cho chủ trọ.
    private static readonly string[] OwnerEndpoints =
    [
        "DELETE api/v1/bank-accounts/{id:guid}",
        "DELETE api/v1/bank-feed",
        "DELETE api/v1/invoices/{id:guid}",
        "DELETE api/v1/invoices/{id:guid}/adjustments/{lineId:guid}",
        "DELETE api/v1/rooms/{id:guid}",
        "DELETE api/v1/service-fees/{id:guid}",
        "GET api/v1/bank-accounts",
        "GET api/v1/bank-feed",
        "GET api/v1/bank-transactions",
        "GET api/v1/invoices/{id:guid}",
        "GET api/v1/properties",
        "GET api/v1/properties/{id:guid}",
        "GET api/v1/properties/{propertyId:guid}/debts",
        "GET api/v1/properties/{propertyId:guid}/invoices",
        "GET api/v1/properties/{propertyId:guid}/readings",
        "GET api/v1/properties/{propertyId:guid}/reports",
        "GET api/v1/properties/{propertyId:guid}/rooms",
        "GET api/v1/properties/{propertyId:guid}/service-fees",
        "GET api/v1/properties/{propertyId:guid}/tariffs",
        "POST api/v1/bank-accounts",
        "POST api/v1/bank-feed",
        "POST api/v1/bank-transactions/{id:guid}/assign",
        "POST api/v1/bank-transactions/{id:guid}/ignore",
        "POST api/v1/bank-transactions/{id:guid}/rematch",
        "POST api/v1/invoices/{id:guid}/adjustments",
        "POST api/v1/invoices/{id:guid}/issue",
        "POST api/v1/invoices/{id:guid}/payments",
        "POST api/v1/invoices/{id:guid}/payments/{paymentId:guid}/void",
        "POST api/v1/invoices/{id:guid}/void",
        "POST api/v1/properties",
        "POST api/v1/properties/{propertyId:guid}/invoices/generate",
        "POST api/v1/properties/{propertyId:guid}/invoices/issue",
        "POST api/v1/properties/{propertyId:guid}/rooms",
        "POST api/v1/properties/{propertyId:guid}/rooms/bulk",
        "POST api/v1/properties/{propertyId:guid}/service-fees",
        "POST api/v1/rooms/{id:guid}/tenants",
        "POST api/v1/tenants/{id:guid}/checkout",
        "POST api/v1/tenants/{id:guid}/checkout/preview",
        "PUT api/v1/bank-accounts/{id:guid}",
        "PUT api/v1/properties/{id:guid}",
        "PUT api/v1/properties/{propertyId:guid}/readings",
        "PUT api/v1/properties/{propertyId:guid}/tariffs",
        "PUT api/v1/rooms/{id:guid}",
        "PUT api/v1/service-fees/{id:guid}",
        "PUT api/v1/tenants/{id:guid}",
    ];

    // API quản trị, chỉ dành cho admin.
    private static readonly string[] AdminEndpoints =
    [
        "GET api/v1/admin/audit-logs",
        "GET api/v1/admin/overview",
        "GET api/v1/admin/owners",
        "GET api/v1/admin/owners/{id:guid}",
        "GET api/v1/admin/owners/{id:guid}/logins",
        "POST api/v1/admin/owners/{id:guid}/lock",
        "POST api/v1/admin/owners/{id:guid}/reset-password",
        "POST api/v1/admin/owners/{id:guid}/unlock",
    ];

    [Fact]
    public void Admin_endpoints_are_exactly_the_expected_ones_and_admin_only()
    {
        var actual = Endpoints().Where(e => e.Route.Contains("api/v1/admin")).ToList();

        Assert.Equal(AdminEndpoints, actual.Select(e => e.Route).Order(StringComparer.Ordinal));
        Assert.All(actual, e => Assert.Equal("Admin", e.Policy));
    }

    [Fact]
    public void Business_endpoints_are_exactly_the_expected_ones_and_owner_only()
    {
        var actual = Endpoints()
            .Where(e => !e.Route.Contains("api/v1/auth") && !e.Route.Contains("api/v1/public") && !e.Route.Contains("api/v1/admin")
                && !e.Route.Contains("api/v1/webhooks"))
            .ToList();

        Assert.Equal(OwnerEndpoints, actual.Select(e => e.Route).Order(StringComparer.Ordinal));
        Assert.All(actual, e => Assert.Equal("Owner", e.Roles));
    }

    // Phần không cần đăng nhập chỉ được đọc một hóa đơn theo mã trong link.
    [Fact]
    public void Only_one_public_endpoint_exists()
    {
        var actual = Endpoints().Where(e => e.Route.Contains("api/v1/public"));

        Assert.Equal("GET api/v1/public/invoices/{token}", Assert.Single(actual).Route);
    }

    // Webhook ngân hàng là API ẩn danh duy nhất ngoài đăng nhập và link hóa đơn; bảo vệ bằng khóa trong header.
    [Fact]
    public void Only_one_webhook_endpoint_exists_and_it_is_anonymous()
    {
        var actual = Assert.Single(Endpoints(), e => e.Route.Contains("api/v1/webhooks"));

        Assert.Equal("POST api/v1/webhooks/bank/{provider}/{integrationId:guid}", actual.Route);
        Assert.Null(actual.Roles);
        Assert.Null(actual.Policy);
    }

    // Đọc bảng định tuyến mà MVC dựng ra, không cần chạy máy chủ hay database.
    private static List<(string Route, string? Roles, string? Policy)> Endpoints()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddControllers().AddApplicationPart(typeof(PropertiesController).Assembly);
        using var app = builder.Build();

        return app.Services.GetRequiredService<IActionDescriptorCollectionProvider>().ActionDescriptors.Items
            .SelectMany(action => action.ActionConstraints!.OfType<HttpMethodActionConstraint>()
                .SelectMany(constraint => constraint.HttpMethods)
                .Select(method => (
                    $"{method} {action.AttributeRouteInfo!.Template}",
                    action.EndpointMetadata.OfType<AuthorizeAttribute>().FirstOrDefault()?.Roles,
                    action.EndpointMetadata.OfType<AuthorizeAttribute>().FirstOrDefault()?.Policy)))
            .ToList();
    }
}
