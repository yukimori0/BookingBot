namespace BookingBot.Data;

public sealed class Appointment
{
    public int Id { get; set; }
    public long ChatId { get; set; }
    public required string ClientName { get; set; }

    public int ServiceId { get; set; }
    public Service Service { get; set; } = null!;

    public DateTime StartsAt { get; set; }

    public DateTime EndsAt { get; set; }

    public bool IsCancelled { get; set; }
    public bool ReminderSent { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
