using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;

namespace Nazarix.Api.Middleware;

public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    : IExceptionHandler
{
    public ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var correlationId = httpContext.Items[CorrelationIdMiddleware.HeaderName]?.ToString()
            ?? httpContext.TraceIdentifier;
        var traceId = Activity.Current?.TraceId.ToString() ?? httpContext.TraceIdentifier;

        logger.LogError(
            exception,
            "Unhandled exception during {Method} {Path} (CorrelationId: {CorrelationId}, TraceId: {TraceId})",
            httpContext.Request.Method,
            httpContext.Request.Path.Value ?? "/",
            correlationId,
            traceId);

        // Return false so ProblemDetails middleware produces the standardized RFC 7807 response.
        return ValueTask.FromResult(false);
    }
}
