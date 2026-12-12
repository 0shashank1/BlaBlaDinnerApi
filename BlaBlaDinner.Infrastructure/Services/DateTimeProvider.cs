using BlaBlaDinner.Application.Common.Interfaces.Services;

namespace BlaBlaDinner.Infrastructure.Services;

public class DateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}
