using System.Diagnostics;
using Mundialito.Domain.Common;

namespace Mundialito.Api.Infrastructure;

/// <summary>Maps domain/application errors to HTTP responses (RFC 7807 problem details).</summary>
public static class ResultExtensions
{
    public static IResult ToProblem(this Error error, HttpContext httpContext)
    {
        var status = error.Type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status500InternalServerError
        };

        var title = error.Type switch
        {
            ErrorType.Validation => "Bad Request",
            ErrorType.NotFound => "Not Found",
            ErrorType.Conflict => "Conflict",
            _ => "Server Error"
        };

        return TypedResults.Problem(
            title: title,
            detail: error.Message,
            statusCode: status,
            extensions: new Dictionary<string, object?>
            {
                ["errorCode"] = error.Code,
                ["traceId"] = Activity.Current?.TraceId.ToString() ?? httpContext.TraceIdentifier,
                ["correlationId"] = httpContext.Items[CorrelationIdKeys.ItemKey]
            });
    }

    /// <summary>200 OK with the value, or the mapped problem.</summary>
    public static IResult ToOk<T>(this Result<T> result, HttpContext httpContext) =>
        result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem(httpContext);

    /// <summary>204 No Content, or the mapped problem.</summary>
    public static IResult ToNoContent(this Result result, HttpContext httpContext) =>
        result.IsSuccess ? TypedResults.NoContent() : result.Error.ToProblem(httpContext);

    /// <summary>201 Created with a Location header, or the mapped problem.</summary>
    public static IResult ToCreated(this Result<Guid> result, HttpContext httpContext, Func<Guid, string> location) =>
        result.IsSuccess
            ? TypedResults.Created(location(result.Value), new { id = result.Value })
            : result.Error.ToProblem(httpContext);
}

public static class CorrelationIdKeys
{
    public const string HeaderName = "X-Correlation-Id";
    public const string TraceHeaderName = "X-Trace-Id";
    public const string ItemKey = "CorrelationId";
}
