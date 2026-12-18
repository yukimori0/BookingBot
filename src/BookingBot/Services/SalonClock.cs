using BookingBot.Configuration;
using Microsoft.Extensions.Options;

namespace BookingBot.Services;

/// <summary>Текущее время в часовом поясе салона.</summary>
public sealed class SalonClock(TimeProvider timeProvider, IOptions<BotOptions> options)
{
    private readonly TimeZoneInfo _zone = TimeZoneInfo.FindSystemTimeZoneById(options.Value.TimeZone);

    public DateTime Now => TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), _zone).DateTime;

    public DateOnly Today => DateOnly.FromDateTime(Now);

    public DateTime UtcNow => timeProvider.GetUtcNow().UtcDateTime;
}
