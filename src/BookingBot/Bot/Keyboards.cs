using BookingBot.Data;
using Telegram.Bot.Types.ReplyMarkups;

namespace BookingBot.Bot;

public static class Keyboards
{
    public static ReplyKeyboardMarkup MainMenu { get; } = new(new[]
    {
        new KeyboardButton[] { Texts.MenuBook, Texts.MenuMyAppointments },
        new KeyboardButton[] { Texts.MenuServices, Texts.MenuContacts },
    })
    { ResizeKeyboard = true };

    public static InlineKeyboardMarkup Services(IEnumerable<Service> services) =>
        new(services.Select(s => new[]
        {
            InlineKeyboardButton.WithCallbackData($"{s.Name} · {Texts.Price(s.Price)}", Callbacks.Service(s.Id)),
        }));

    public static InlineKeyboardMarkup Dates(int serviceId, IEnumerable<DateOnly> dates) =>
        new(dates.Chunk(2)
            .Select(row => row.Select(d => InlineKeyboardButton.WithCallbackData(Texts.Date(d), Callbacks.Day(serviceId, d))))
            .Append([InlineKeyboardButton.WithCallbackData("« К услугам", Callbacks.Services)]));

    public static InlineKeyboardMarkup Slots(int serviceId, IEnumerable<DateTime> slots) =>
        new(slots.Chunk(4)
            .Select(row => row.Select(t => InlineKeyboardButton.WithCallbackData(t.ToString("HH:mm"), Callbacks.Slot(serviceId, t))))
            .Append([InlineKeyboardButton.WithCallbackData("« К датам", Callbacks.Service(serviceId))]));

    public static InlineKeyboardMarkup Confirm(int serviceId, DateTime t) =>
        new(new[]
        {
            InlineKeyboardButton.WithCallbackData("✅ Подтвердить", Callbacks.Confirm(serviceId, t)),
            InlineKeyboardButton.WithCallbackData("« Другое время", Callbacks.Day(serviceId, DateOnly.FromDateTime(t))),
        });

    public static InlineKeyboardMarkup MyAppointments(IEnumerable<Appointment> appointments) =>
        new(appointments.Select(a => new[]
        {
            InlineKeyboardButton.WithCallbackData($"❌ Отменить: {Texts.DateTime(a.StartsAt)}", Callbacks.Cancel(a.Id)),
        }));

    public static InlineKeyboardMarkup CancelConfirm(int appointmentId) =>
        new(new[]
        {
            InlineKeyboardButton.WithCallbackData("Да, отменить", Callbacks.CancelConfirm(appointmentId)),
            InlineKeyboardButton.WithCallbackData("Нет", Callbacks.Menu),
        });
}
