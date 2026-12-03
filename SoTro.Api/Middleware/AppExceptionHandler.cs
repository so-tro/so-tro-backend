using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using SoTro.Domain.Exceptions;

namespace SoTro.Api.Middleware;

/// <summary>Đổi AppException thành ProblemDetails. Lỗi khác để framework trả 500.</summary>
public class AppExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    // Chỉ xử lý AppException; trả false để framework tự trả 500 cho lỗi khác.
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        if (exception is not AppException app) return false;

        var status = app.Kind switch
        {
            ErrorKind.Validation => StatusCodes.Status400BadRequest,
            ErrorKind.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorKind.Forbidden => StatusCodes.Status403Forbidden,
            ErrorKind.NotFound => StatusCodes.Status404NotFound,
            ErrorKind.Conflict => StatusCodes.Status409Conflict,
            ErrorKind.TooManyRequests => StatusCodes.Status429TooManyRequests,
            _ => StatusCodes.Status500InternalServerError,
        };
        context.Response.StatusCode = status;

        ProblemDetails problem = app.Errors is null
            ? new ProblemDetails { Status = status, Detail = app.Message }
            : new ValidationProblemDetails(app.Errors) { Status = status, Detail = app.Message };
        problem.Extensions["code"] = app.Code;

        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = problem,
        });
    }
}
