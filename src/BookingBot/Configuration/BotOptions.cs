namespace BookingBot.Configuration;

public sealed class BotOptions
{
    public const string Section = "Bot";

    public string Token { get; set; } = string.Empty;

    public string TimeZone { get; set; } = "Russian Standard Time";

    public TimeOnly WorkdayStart { get; set; } = new(9, 0);
    public TimeOnly WorkdayEnd { get; set; } = new(19, 0);

    public int SlotStepMinutes { get; set; } = 30;

    public int BookingDaysAhead { get; set; } = 7;

    public DayOfWeek[] DaysOff { get; set; } = [DayOfWeek.Sunday];

    public int ReminderHoursBefore { get; set; } = 24;

    public string ContactsText { get; set; } = "📞 +7 (000) 000-00-00\n📍 Адрес салона";
}
