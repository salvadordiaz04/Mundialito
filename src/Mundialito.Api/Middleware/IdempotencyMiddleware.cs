using System.Security.Cryptography;
using Mundialito.Api.Infrastructure;
using Mundialito.Application.Abstractions.Idempotency;

namespace Mundialito.Api.Middleware;

/// <summary>Marks an endpoint as requiring an Idempotency-Key header.</summary>
public sealed class IdempotentAttribute : Attribute;

public static class IdempotencyEndpointExtensions
{
    public static RouteHandlerBuilder RequireIdempotencyKey(this RouteHandlerBuilder builder) =>
        builder.WithMetadata(new IdempotentAttribute());
}

/// <summary>
/// For endpoints marked with <see cref="IdempotentAttribute"/>:
/// - requires the Idempotency-Key header (400 if missing),
/// - executes the request once and stores the response,
/// - replays the stored response for a repeated request with the same key and payload,
/// - returns 409 if the key is reused with a different payload.
/// </summary>
public sealed class IdempotencyMiddleware(RequestDelegate next)
{
    public const string ReplayedHeader = "Idempotent-Replayed";

    public async Task InvokeAsync(HttpContext context, IdempotencyService idempotency)
    {
        if (context.GetEndpoint()?.Metadata.GetMetadata<IdempotentAttribute>() is null)
        {
            await next(context);
            return;
        }

        var key = context.Request.Headers[IdempotencyErrors.HeaderName].FirstOrDefault();
        if (key is null)
        {
            await IdempotencyErrors.MissingKey.ToProblem(context).ExecuteAsync(context);
            return;
        }
        if (string.IsNullOrWhiteSpace(key) || key.Length > IdempotencyErrors.MaxKeyLength)
        {
            await IdempotencyErrors.InvalidKey.ToProblem(context).ExecuteAsync(context);
            return;
        }

        var path = $"{context.Request.Method} {context.Request.Path}";
        var hash = await HashBodyAsync(context.Request, path);

        var originalBody = context.Response.Body;
        await using var buffer = new MemoryStream();

        var outcome = await idempotency.ExecuteAsync(key, path, hash, async () =>
        {
            context.Response.Body = buffer;
            try
            {
                await next(context);
            }
            finally
            {
                context.Response.Body = originalBody;
            }

            buffer.Position = 0;
            var body = await new StreamReader(buffer).ReadToEndAsync();
            return new IdempotentResponse(context.Response.StatusCode, body, context.Response.Headers.Location.FirstOrDefault());
        }, context.RequestAborted);

        switch (outcome.Kind)
        {
            case IdempotencyOutcomeKind.KeyReusedWithDifferentPayload:
                context.Response.Clear();
                await IdempotencyErrors.KeyReused.ToProblem(context).ExecuteAsync(context);
                break;

            case IdempotencyOutcomeKind.Replayed:
                if (!context.Response.HasStarted)
                    context.Response.Clear();
                context.Response.StatusCode = outcome.Response!.StatusCode;
                context.Response.Headers[ReplayedHeader] = "true";
                if (outcome.Response.Location is not null)
                    context.Response.Headers.Location = outcome.Response.Location;
                if (!string.IsNullOrEmpty(outcome.Response.Body))
                {
                    context.Response.ContentType = "application/json; charset=utf-8";
                    await context.Response.WriteAsync(outcome.Response.Body, context.RequestAborted);
                }
                break;

            default:
                buffer.Position = 0;
                await buffer.CopyToAsync(originalBody, context.RequestAborted);
                break;
        }
    }

    private static async Task<string> HashBodyAsync(HttpRequest request, string path)
    {
        request.EnableBuffering();
        using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        sha.AppendData(System.Text.Encoding.UTF8.GetBytes(path));

        var bytes = new byte[8192];
        int read;
        while ((read = await request.Body.ReadAsync(bytes)) > 0)
            sha.AppendData(bytes, 0, read);

        request.Body.Position = 0;
        return Convert.ToHexString(sha.GetHashAndReset());
    }
}
