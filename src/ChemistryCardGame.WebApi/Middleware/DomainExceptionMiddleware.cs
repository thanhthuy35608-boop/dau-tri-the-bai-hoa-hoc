using ChemistryCardGame.Core.Exceptions;

namespace ChemistryCardGame.WebApi.Middleware;

public sealed class DomainExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<DomainExceptionMiddleware> _logger;

    public DomainExceptionMiddleware(RequestDelegate next, ILogger<DomainExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (DomainException ex)
        {
            int status = ex switch
            {
                RoomNotFoundException => StatusCodes.Status404NotFound,
                RoomAccessDeniedException => StatusCodes.Status403Forbidden,
                DuplicateActionException => StatusCodes.Status409Conflict,
                _ => StatusCodes.Status400BadRequest
            };

            context.Response.StatusCode = status;
            await context.Response.WriteAsJsonAsync(new
            {
                errorCode = ex.ErrorCode,
                message = ex.Message
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled server error at {Path}", context.Request.Path);
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            await context.Response.WriteAsJsonAsync(new
            {
                errorCode = "INTERNAL_ERROR",
                message = "Đã xảy ra lỗi hệ thống. Vui lòng thử lại."
            });
        }
    }
}
