using System.Diagnostics;
using Mundialito.Api.Infrastructure;
using Serilog.Context;

namespace Mundialito.Api.Middleware;

/// <summary>
/// Assigns a CorrelationId to every request (taken from the X-Correlation-Id header or generated),
/// makes sure there is a TraceId, returns both as response headers, and attaches them to every log entry.
/// </summary>
public sealed class CorrelationIdMiddleware(RequestDelegate next)
{
    private const int MaxLength = 64;

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = context.Request.Headers[CorrelationIdKeys.HeaderName].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(correlationId) || correlationId.Length > MaxLength)
            correlationId = Guid.NewGuid().ToString("N");

        // ASP.NET Core normally creates an Activity per request; create one if it did not.
        using var fallbackActivity = Activity.Current is null
            ? new Activity("Mundialito.HttpRequest").Start()
            : null;
        var traceId = Activity.Current!.TraceId.ToString();

        Activity.Current.SetTag("correlation.id", correlationId);
        context.Items[CorrelationIdKeys.ItemKey] = correlationId;
        context.TraceIdentifier = traceId;

        context.Response.OnStarting(() =>
        {
            context.Response.Headers[CorrelationIdKeys.HeaderName] = correlationId;
            context.Response.Headers[CorrelationIdKeys.TraceHeaderName] = traceId;
            return Task.CompletedTask;
        });

        using (LogContext.PushProperty("CorrelationId", correlationId))
        using (LogContext.PushProperty("TraceId", traceId))
        {
            await next(context);
        }
    }
}
