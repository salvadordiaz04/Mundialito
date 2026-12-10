using System.Text.Json.Serialization;
using Mundialito.Api.Endpoints;
using Mundialito.Api.Middleware;
using Mundialito.Application;
using Mundialito.Infrastructure;
using Mundialito.Infrastructure.Seed;
using Serilog;
using Serilog.Events;
using Serilog.Formatting.Compact;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // Structured logging. JSON in containers/production, readable text in Development.
    builder.Host.UseSerilog((context, services, logger) =>
    {
        logger
            .ReadFrom.Configuration(context.Configuration)
            .ReadFrom.Services(services)
            .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .Enrich.WithProperty("Application", "Mundialito.Api");

        if (context.HostingEnvironment.IsDevelopment())
            logger.WriteTo.Console(outputTemplate:
                "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj} {{CorrelationId={CorrelationId} TraceId={TraceId}}}{NewLine}{Exception}");
        else
            logger.WriteTo.Console(new RenderedCompactJsonFormatter());
    });

    builder.Services.ConfigureHttpJsonOptions(options =>
        options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

    builder.Services.AddProblemDetails();
    builder.Services.AddExceptionHandler<UnhandledExceptionHandler>();
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(options => options.OperationFilter<Mundialito.Api.Infrastructure.IdempotencyKeyOperationFilter>());

    var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? ["http://localhost:3000"];
    builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
        .WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()
        .WithExposedHeaders("Location", "X-Correlation-Id", "X-Trace-Id", IdempotencyMiddleware.ReplayedHeader)));

    builder.Services
        .AddApplication()
        .AddInfrastructure(builder.Configuration);

    var app = builder.Build();

    app.UseExceptionHandler();
    app.UseMiddleware<CorrelationIdMiddleware>();
    app.UseMiddleware<RequestLoggingMiddleware>();

    app.UseSwagger();
    app.UseSwaggerUI();

    app.UseCors();
    app.UseRouting();
    app.UseMiddleware<IdempotencyMiddleware>();

    app.MapGet("/health", () => Results.Ok(new { status = "Healthy" })).WithTags("Health");
    app.MapTeamEndpoints();
    app.MapPlayerEndpoints();
    app.MapMatchEndpoints();
    app.MapClaimEndpoints();
    app.MapStandingsEndpoints();

    await DatabaseInitializer.InitializeAsync(app.Services);

    await app.RunAsync();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "The API terminated unexpectedly");
}
finally
{
    await Log.CloseAndFlushAsync();
}
