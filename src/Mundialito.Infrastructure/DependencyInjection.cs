using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Mundialito.Application;
using Mundialito.Application.Abstractions.Data;
using Mundialito.Application.Abstractions.Events;
using Mundialito.Application.Abstractions.Idempotency;
using Mundialito.Application.Abstractions.Messaging;
using Mundialito.Application.Abstractions.Time;
using Mundialito.Infrastructure.Events;
using Mundialito.Infrastructure.Idempotency;
using Mundialito.Infrastructure.Persistence;
using Mundialito.Infrastructure.Persistence.Repositories;
using Mundialito.Infrastructure.Time;

namespace Mundialito.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Mundialito")
            ?? throw new InvalidOperationException("Connection string 'Mundialito' is not configured.");

        // Write side: EF Core.
        services.AddDbContext<MundialitoDbContext>(options => options.UseSqlServer(connectionString));
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<ITeamRepository, TeamRepository>();
        services.AddScoped<IPlayerRepository, PlayerRepository>();
        services.AddScoped<IMatchRepository, MatchRepository>();

        // Read side: Dapper.
        services.AddSingleton<ISqlConnectionFactory>(new SqlConnectionFactory(connectionString));
        services.AddClosedGenericImplementations(typeof(DependencyInjection).Assembly, typeof(IQueryHandler<,>));

        services.AddScoped<IDomainEventPublisher, DomainEventPublisher>();
        services.AddScoped<IIdempotencyStore, SqlIdempotencyStore>();
        services.AddSingleton<IDateTimeProvider, DateTimeProvider>();

        return services;
    }
}
