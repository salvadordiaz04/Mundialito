using Microsoft.OpenApi.Models;
using Mundialito.Api.Middleware;
using Mundialito.Application.Abstractions.Idempotency;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Mundialito.Api.Infrastructure;

/// <summary>Documents the required Idempotency-Key header on endpoints marked as idempotent.</summary>
public sealed class IdempotencyKeyOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var isIdempotent = context.ApiDescription.ActionDescriptor.EndpointMetadata.OfType<IdempotentAttribute>().Any();
        if (!isIdempotent)
            return;

        operation.Parameters ??= [];
        operation.Parameters.Add(new OpenApiParameter
        {
            Name = IdempotencyErrors.HeaderName,
            In = ParameterLocation.Header,
            Required = true,
            Description = "Unique key per logical request (e.g. a GUID). Repeating it returns the original response.",
            Schema = new OpenApiSchema { Type = "string" }
        });
    }
}
