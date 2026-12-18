namespace BookingBot.Configuration;

/// <summary>Настройки бота. Токен задаётся вне репозитория: appsettings.Local.json или переменная окружения Bot__Token.</summary>
public sealed class BotOptions
{
    public const string Section = "Bot";

    public string Token { get; set; } = string.Empty;

    /// <summary>Часовой пояс салона (Windows или IANA id).</summary>
    public string TimeZone { get; set; } = "Russian Standard Time";

    public TimeOnly WorkdayStart { get; set; } = new(9, 0);
    public TimeOnly WorkdayEnd { get; set; } = new(19, 0);

    /// <summary>Шаг сетки свободного времени, минуты.</summary>
    public int SlotStepMinutes { get; set; } = 30;

    /// <summary>На сколько дней вперёд можно записаться.</summary>
    public int BookingDaysAhead { get; set; } = 7;

    /// <summary>Выходные дни недели.</summary>
    public DayOfWeek[] DaysOff { get; set; } = [DayOfWeek.Sunday];

    /// <summary>За сколько часов до визита присылать напоминание.</summary>
    public int ReminderHoursBefore { get; set; } = 24;

    public string ContactsText { get; set; } = "📞 +7 (000) 000-00-00\n📍 Адрес салона";
}
