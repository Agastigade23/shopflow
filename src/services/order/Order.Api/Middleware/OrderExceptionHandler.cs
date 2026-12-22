using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Order.Application.Exceptions;

namespace Order.Api.Middleware;

public sealed class OrderExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<OrderExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, detail) = exception switch
        {
            InvalidOrderException =>
                (StatusCodes.Status400BadRequest, "Invalid order", exception.Message),
            OutOfStockException =>
                (StatusCodes.Status409Conflict, "Insufficient stock", exception.Message),
            ArgumentException =>
                (StatusCodes.Status400BadRequest, "Invalid order", "The order request is invalid."),
            _ => (0, string.Empty, string.Empty),
        };

        if (statusCode == 0)
        {
            return false;
        }

        logger.LogInformation("Order request rejected with status {StatusCode}", statusCode);
        httpContext.Response.StatusCode = statusCode;
        await problemDetailsService.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = new ProblemDetails
            {
                Status = statusCode,
                Title = title,
                Detail = detail,
                Instance = httpContext.Request.Path,
            },
        });
        return true;
    }
}
