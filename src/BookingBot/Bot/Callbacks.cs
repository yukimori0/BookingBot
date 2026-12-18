using System.Globalization;

namespace BookingBot.Bot;

/// <summary>Форматы callback_data для inline-кнопок (не длиннее 64 байт).</summary>
public static class Callbacks
{
    public const string Services = "book";
    public const string Menu = "menu";
    private const string DateFormat = "yyyyMMdd";
    private const string SlotFormat = "yyyyMMddHHmm";

    public static string Service(int serviceId) => $"svc:{serviceId}";
    public static string Day(int serviceId, DateOnly d) => $"day:{serviceId}:{d.ToString(DateFormat, CultureInfo.InvariantCulture)}";
    public static string Slot(int serviceId, DateTime t) => $"slot:{serviceId}:{t.ToString(SlotFormat, CultureInfo.InvariantCulture)}";
    public static string Confirm(int serviceId, DateTime t) => $"ok:{serviceId}:{t.ToString(SlotFormat, CultureInfo.InvariantCulture)}";
    public static string Cancel(int appointmentId) => $"cancel:{appointmentId}";
    public static string CancelConfirm(int appointmentId) => $"cancelok:{appointmentId}";

    public static bool TryParseDate(string s, out DateOnly d) =>
        DateOnly.TryParseExact(s, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out d);

    public static bool TryParseSlot(string s, out DateTime t) =>
        System.DateTime.TryParseExact(s, SlotFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out t);
}
