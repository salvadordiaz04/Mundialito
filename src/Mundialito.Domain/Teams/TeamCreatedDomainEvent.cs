using Mundialito.Domain.Common;

namespace Mundialito.Domain.Teams;

public sealed record TeamCreatedDomainEvent(Guid TeamId, string TeamName) : DomainEvent;
