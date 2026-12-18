namespace BookingBot.Data;

public sealed class Appointment
{
    public int Id { get; set; }
    public long ChatId { get; set; }
    public required string ClientName { get; set; }

    public int ServiceId { get; set; }
    public Service Service { get; set; } = null!;

    /// <summary>Время начала в часовом поясе салона.</summary>
    public DateTime StartsAt { get; set; }

    /// <summary>Время окончания в часовом поясе салона.</summary>
    public DateTime EndsAt { get; set; }

    public bool IsCancelled { get; set; }
    public bool ReminderSent { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
