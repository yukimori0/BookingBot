using System.Globalization;

namespace BookingBot.Bot;

public static class Texts
{
    public static readonly CultureInfo Ru = CultureInfo.GetCultureInfo("ru-RU");

    public const string MenuBook = "📅 Записаться";
    public const string MenuMyAppointments = "📋 Мои записи";
    public const string MenuServices = "💇 Услуги и цены";
    public const string MenuContacts = "📞 Контакты";

    public const string Welcome =
        "Здравствуйте! Я помогу записаться на услугу, посмотреть или отменить запись. " +
        "За сутки до визита пришлю напоминание.\n\nВыберите пункт меню:";

    public static string Date(DateOnly d) => d.ToString("ddd, d MMMM", Ru);
    public static string DateTime(DateTime d) => d.ToString("ddd, d MMMM, HH:mm", Ru);
    public static string Price(decimal p) => p.ToString("#,0 ₽", Ru);
}
