using System.Diagnostics;

namespace Mundialito.Api.Middleware;

/// <summary>
/// Logs one structured entry per request with its duration. Level depends on the outcome:
/// 2xx/3xx Information, 4xx Warning, 5xx Error. Bodies and headers are never logged.
/// </summary>
public sealed class RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var start = Stopwatch.GetTimestamp();
        logger.LogDebug("HTTP {Method} {Path} started", context.Request.Method, context.Request.Path);

        await next(context);

        var elapsedMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        var status = context.Response.StatusCode;
        var level = status >= 500 ? LogLevel.Error : status >= 400 ? LogLevel.Warning : LogLevel.Information;

        logger.Log(level, "HTTP {Method} {Path} responded {StatusCode} in {ElapsedMs:0.0} ms",
            context.Request.Method, context.Request.Path, status, elapsedMs);
    }
}
