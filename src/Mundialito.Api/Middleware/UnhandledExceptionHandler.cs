using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;
using Mundialito.Api.Infrastructure;

namespace Mundialito.Api.Middleware;

/// <summary>
/// Last line of defense for unexpected failures. Business errors never get here: they travel as Result values.
/// </summary>
public sealed class UnhandledExceptionHandler(ILogger<UnhandledExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is BadHttpRequestException badRequest)
        {
            logger.LogWarning("Malformed request: {Reason}", badRequest.Message);
            await TypedResults.Problem(
                title: "Bad Request",
                detail: "The request body or parameters are not valid.",
                statusCode: StatusCodes.Status400BadRequest,
                extensions: Extensions(httpContext, "Request.Malformed")).ExecuteAsync(httpContext);
            return true;
        }

        logger.LogError(exception, "Unhandled exception while processing {Method} {Path}",
            httpContext.Request.Method, httpContext.Request.Path);

        await TypedResults.Problem(
            title: "Server Error",
            detail: "An unexpected error occurred.",
            statusCode: StatusCodes.Status500InternalServerError,
            extensions: Extensions(httpContext, "Server.Unexpected")).ExecuteAsync(httpContext);
        return true;
    }

    private static Dictionary<string, object?> Extensions(HttpContext httpContext, string code) => new()
    {
        ["errorCode"] = code,
        ["traceId"] = Activity.Current?.TraceId.ToString() ?? httpContext.TraceIdentifier,
        ["correlationId"] = httpContext.Items[CorrelationIdKeys.ItemKey]
    };
}
