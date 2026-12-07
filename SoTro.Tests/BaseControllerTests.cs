using Microsoft.AspNetCore.Mvc;
using SoTro.Api.Controllers.Base;
using SoTro.Application.Interfaces.Services;
using SoTro.Domain.Exceptions;

namespace SoTro.Tests;

/// <summary>Hành vi mặc định của các controller base, dùng service giả.</summary>
public class BaseControllerTests
{
    // Service giả: ghi lại lời gọi; id rỗng thì coi như không tìm thấy.
    private sealed class FakeService : ICrudService<string, string>
    {
        public List<string> Calls { get; } = [];

        public Task<IReadOnlyList<string>> ListAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<string>>(["a"]);

        public Task<string> GetAsync(Guid id, CancellationToken ct) => Task.FromResult("one");

        public Task<string> CreateAsync(string request, CancellationToken ct) => Record($"create {request}", request);

        public Task<string> UpdateAsync(Guid id, string request, CancellationToken ct) =>
            id == Guid.Empty
                ? throw new AppException(ErrorKind.NotFound, "missing", "Không có.")
                : Record($"update {request}", request);

        public Task DeleteAsync(Guid id, CancellationToken ct) => Record($"delete {id}", "");

        private Task<string> Record(string call, string result)
        {
            Calls.Add(call);
            return Task.FromResult(result);
        }
    }

    private sealed class FakeController(FakeService service) : CrudController<FakeService, string, string>(service);

    private sealed class FakeChildService : IPropertyChildService<string, string>
    {
        public Task<IReadOnlyList<string>> ListAsync(Guid propertyId, CancellationToken ct) =>
            propertyId == Guid.Empty
                ? throw new AppException(ErrorKind.NotFound, "property_not_found", "Không có.")
                : Task.FromResult<IReadOnlyList<string>>([propertyId.ToString()]);

        public Task<string> UpdateAsync(Guid id, string request, CancellationToken ct) => Task.FromResult(request);

        public Task DeleteAsync(Guid id, CancellationToken ct) => Task.CompletedTask;
    }

    private sealed class FakeChildController(FakeChildService service)
        : PropertyChildController<FakeChildService, string, string>(service);

    private readonly FakeService _service = new();

    [Fact]
    public async Task Child_list_is_scoped_to_the_property()
    {
        var controller = new FakeChildController(new FakeChildService());
        var propertyId = Guid.NewGuid();

        var result = (await controller.List(propertyId, default)).Result;
        Assert.Equal(new[] { propertyId.ToString() }, Value<IReadOnlyList<string>>(result));

        var missing = await Assert.ThrowsAsync<AppException>(() => controller.List(Guid.Empty, default));
        Assert.Equal(ErrorKind.NotFound, missing.Kind);
    }

    [Fact]
    public async Task Actions_pass_through_to_the_service()
    {
        var controller = new FakeController(_service);
        var id = Guid.NewGuid();

        Assert.Equal(new[] { "a" }, Value<IReadOnlyList<string>>((await controller.List(default)).Result));
        Assert.Equal("one", Value<string>((await controller.Get(id, default)).Result));
        Assert.Equal("x", Value<string>((await controller.Create("x", default)).Result));
        Assert.Equal("y", Value<string>((await controller.Update(id, "y", default)).Result));
        Assert.IsType<NoContentResult>(await controller.Delete(id, default));

        Assert.Equal(new[] { "create x", "update y", $"delete {id}" }, _service.Calls);
    }

    // Lỗi để nguyên cho AppExceptionHandler đổi thành mã HTTP.
    [Fact]
    public async Task Service_errors_are_not_swallowed()
    {
        var error = await Assert.ThrowsAsync<AppException>(
            () => new FakeController(_service).Update(Guid.Empty, "y", default));

        Assert.Equal(ErrorKind.NotFound, error.Kind);
    }

    private static T Value<T>(IActionResult? result) => Assert.IsAssignableFrom<T>(Assert.IsType<OkObjectResult>(result).Value);
}
