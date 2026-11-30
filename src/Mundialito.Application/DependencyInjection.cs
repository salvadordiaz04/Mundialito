using Microsoft.Extensions.DependencyInjection;
using Mundialito.Application.Abstractions.Events;
using Mundialito.Application.Abstractions.Idempotency;
using Mundialito.Application.Abstractions.Messaging;

namespace Mundialito.Application;

public static class DependencyInjection
{
    /// <summary>Registers command handlers and domain event handlers found in this assembly.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IdempotencyService>();
        services.AddClosedGenericImplementations(typeof(DependencyInjection).Assembly,
            typeof(ICommandHandler<>), typeof(ICommandHandler<,>), typeof(IDomainEventHandler<>));
        return services;
    }

    /// <summary>
    /// Registers every non-abstract class in <paramref name="assembly"/> that implements one of the
    /// given open generic interfaces (e.g. ICommandHandler&lt;,&gt;) as a scoped service.
    /// </summary>
    public static IServiceCollection AddClosedGenericImplementations(
        this IServiceCollection services, System.Reflection.Assembly assembly, params Type[] openGenericInterfaces)
    {
        var implementations = assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false });

        foreach (var implementation in implementations)
        {
            foreach (var serviceType in implementation.GetInterfaces()
                         .Where(i => i.IsGenericType && openGenericInterfaces.Contains(i.GetGenericTypeDefinition())))
            {
                services.AddScoped(serviceType, implementation);
            }
        }

        return services;
    }
}
