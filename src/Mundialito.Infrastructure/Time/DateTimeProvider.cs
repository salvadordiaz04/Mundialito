using Mundialito.Application.Abstractions.Time;

namespace Mundialito.Infrastructure.Time;

internal sealed class DateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}
