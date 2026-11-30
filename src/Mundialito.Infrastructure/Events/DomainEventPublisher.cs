using System.Collections.Concurrent;
using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Mundialito.Application.Abstractions.Events;
using Mundialito.Domain.Common;

namespace Mundialito.Infrastructure.Events;

/// <summary>
/// In-process publisher: resolves every IDomainEventHandler&lt;TEvent&gt; for each event.
/// A failing handler is logged and does not undo the already committed transaction.
/// </summary>
internal sealed class DomainEventPublisher(IServiceProvider serviceProvider, ILogger<DomainEventPublisher> logger)
    : IDomainEventPublisher
{
    private static readonly ConcurrentDictionary<Type, (Type HandlerType, MethodInfo Handle)> Cache = new();

    public async Task PublishAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken cancellationToken)
    {
        foreach (var domainEvent in domainEvents)
        {
            var (handlerType, handle) = Cache.GetOrAdd(domainEvent.GetType(), eventType =>
            {
                var type = typeof(IDomainEventHandler<>).MakeGenericType(eventType);
                return (type, type.GetMethod(nameof(IDomainEventHandler<IDomainEvent>.Handle))!);
            });

            foreach (var handler in serviceProvider.GetServices(handlerType))
            {
                try
                {
                    await (Task)handle.Invoke(handler, [domainEvent, cancellationToken])!;
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Handler {Handler} failed for domain event {EventName} {EventId}",
                        handler!.GetType().Name, domainEvent.GetType().Name, domainEvent.EventId);
                }
            }
        }
    }
}
