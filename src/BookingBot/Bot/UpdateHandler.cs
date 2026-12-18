using BookingBot.Configuration;
using BookingBot.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Telegram.Bot;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;

namespace BookingBot.Bot;

public sealed class UpdateHandler(
    IServiceScopeFactory scopeFactory,
    IOptions<BotOptions> options,
    ILogger<UpdateHandler> logger) : IUpdateHandler
{
    public async Task HandleUpdateAsync(ITelegramBotClient bot, Update update, CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var booking = scope.ServiceProvider.GetRequiredService<BookingService>();

        try
        {
            switch (update.Type)
            {
                case UpdateType.Message when update.Message!.Text is { } text:
                    await OnMessageAsync(bot, booking, update.Message, text, ct);
                    break;
                case UpdateType.CallbackQuery:
                    await OnCallbackAsync(bot, booking, update.CallbackQuery!, ct);
                    break;
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Ошибка обработки обновления {UpdateId}", update.Id);
        }
    }

    public Task HandleErrorAsync(ITelegramBotClient bot, Exception exception, HandleErrorSource source, CancellationToken ct)
    {
        if (exception is ApiRequestException { ErrorCode: 401 })
            logger.LogCritical("Telegram отклонил токен бота (401). Проверьте Bot:Token.");
        else
            logger.LogWarning(exception, "Ошибка Telegram ({Source})", source);
        return Task.Delay(TimeSpan.FromSeconds(2), ct);
    }

    private async Task OnMessageAsync(ITelegramBotClient bot, BookingService booking, Message msg, string text, CancellationToken ct)
    {
        var chatId = msg.Chat.Id;
        switch (text.Trim())
        {
            case "/start":
            case "/menu":
                await bot.SendMessage(chatId, Texts.Welcome, replyMarkup: Keyboards.MainMenu, cancellationToken: ct);
                break;
            case Texts.MenuBook:
            case "/book":
                await ShowServicesAsync(bot, booking, chatId, null, ct);
                break;
            case Texts.MenuMyAppointments:
            case "/my":
                await ShowMyAppointmentsAsync(bot, booking, chatId, null, ct);
                break;
            case Texts.MenuServices:
                var services = await booking.GetServicesAsync(ct);
                var list = string.Join("\n", services.Select(s =>
                    $"• {s.Name} — {Texts.Price(s.Price)}, {s.DurationMinutes} мин"));
                await bot.SendMessage(chatId, "Наши услуги:\n\n" + list, replyMarkup: Keyboards.MainMenu, cancellationToken: ct);
                break;
            case Texts.MenuContacts:
                await bot.SendMessage(chatId, options.Value.ContactsText, replyMarkup: Keyboards.MainMenu, cancellationToken: ct);
                break;
            default:
                await bot.SendMessage(chatId, "Не понял команду. Воспользуйтесь меню ниже 👇", replyMarkup: Keyboards.MainMenu, cancellationToken: ct);
                break;
        }
    }

    private async Task OnCallbackAsync(ITelegramBotClient bot, BookingService booking, CallbackQuery cq, CancellationToken ct)
    {
        if (cq.Message is not { } msg || cq.Data is not { } data)
        {
            await bot.AnswerCallbackQuery(cq.Id, cancellationToken: ct);
            return;
        }

        var chatId = msg.Chat.Id;
        var parts = data.Split(':');
        string? notice = null;

        switch (parts[0])
        {
            case Callbacks.Services:
                await ShowServicesAsync(bot, booking, chatId, msg.MessageId, ct);
                break;

            case Callbacks.Menu:
                await Edit(bot, chatId, msg.MessageId, "Хорошо, ничего не меняю.", null, ct);
                break;

            case "svc" when parts.Length == 2 && int.TryParse(parts[1], out var serviceId):
            {
                var service = await booking.GetServiceAsync(serviceId, ct);
                if (service is null) { notice = "Услуга недоступна"; break; }
                await Edit(bot, chatId, msg.MessageId,
                    $"{service.Name} ({service.DurationMinutes} мин, {Texts.Price(service.Price)}).\nВыберите дату:",
                    Keyboards.Dates(serviceId, booking.GetBookableDates()), ct);
                break;
            }

            case "day" when parts.Length == 3 && int.TryParse(parts[1], out var serviceId)
                                               && Callbacks.TryParseDate(parts[2], out var date):
            {
                var slots = await booking.GetFreeSlotsAsync(serviceId, date, ct);
                var text = slots.Count == 0
                    ? $"На {Texts.Date(date)} свободного времени нет. Выберите другую дату."
                    : $"{Texts.Date(date)}. Выберите время:";
                var keyboard = slots.Count == 0
                    ? Keyboards.Dates(serviceId, booking.GetBookableDates())
                    : Keyboards.Slots(serviceId, slots);
                await Edit(bot, chatId, msg.MessageId, text, keyboard, ct);
                break;
            }

            case "slot" when parts.Length == 3 && int.TryParse(parts[1], out var serviceId)
                                                && Callbacks.TryParseSlot(parts[2], out var time):
            {
                var service = await booking.GetServiceAsync(serviceId, ct);
                if (service is null) { notice = "Услуга недоступна"; break; }
                await Edit(bot, chatId, msg.MessageId,
                    $"Проверьте запись:\n\n{service.Name}\n🗓 {Texts.DateTime(time)}\n💰 {Texts.Price(service.Price)}",
                    Keyboards.Confirm(serviceId, time), ct);
                break;
            }

            case "ok" when parts.Length == 3 && int.TryParse(parts[1], out var serviceId)
                                              && Callbacks.TryParseSlot(parts[2], out var time):
            {
                var name = string.Join(' ', new[] { cq.From.FirstName, cq.From.LastName }.Where(s => !string.IsNullOrWhiteSpace(s)));
                var (result, appointment) = await booking.BookAsync(chatId, name, serviceId, time, ct);
                if (result == BookingResult.Success)
                {
                    await Edit(bot, chatId, msg.MessageId,
                        $"✅ Вы записаны!\n\n{appointment!.Service.Name}\n🗓 {Texts.DateTime(appointment.StartsAt)}\n\n" +
                        $"Напомню за {options.Value.ReminderHoursBefore} ч до визита.", null, ct);
                }
                else
                {
                    notice = "Это время уже занято";
                    var slots = await booking.GetFreeSlotsAsync(serviceId, DateOnly.FromDateTime(time), ct);
                    await Edit(bot, chatId, msg.MessageId, "Увы, это время только что заняли. Выберите другое:",
                        slots.Count > 0 ? Keyboards.Slots(serviceId, slots) : Keyboards.Dates(serviceId, booking.GetBookableDates()), ct);
                }
                break;
            }

            case "cancel" when parts.Length == 2 && int.TryParse(parts[1], out var id):
            {
                var appointment = await booking.GetOwnAsync(chatId, id, ct);
                if (appointment is null) { notice = "Запись не найдена"; break; }
                await Edit(bot, chatId, msg.MessageId,
                    $"Отменить запись «{appointment.Service.Name}» на {Texts.DateTime(appointment.StartsAt)}?",
                    Keyboards.CancelConfirm(id), ct);
                break;
            }

            case "cancelok" when parts.Length == 2 && int.TryParse(parts[1], out var id):
                if (await booking.CancelAsync(chatId, id, ct))
                {
                    notice = "Запись отменена";
                    await ShowMyAppointmentsAsync(bot, booking, chatId, msg.MessageId, ct, "Запись отменена. ");
                }
                else notice = "Не удалось отменить запись";
                break;

            default:
                notice = "Кнопка устарела, откройте меню заново";
                break;
        }

        await bot.AnswerCallbackQuery(cq.Id, notice, cancellationToken: ct);
    }

    private static async Task ShowServicesAsync(ITelegramBotClient bot, BookingService booking, long chatId, int? editMessageId, CancellationToken ct)
    {
        var services = await booking.GetServicesAsync(ct);
        if (services.Count == 0)
        {
            await bot.SendMessage(chatId, "Сейчас нет доступных услуг.", cancellationToken: ct);
            return;
        }
        await SendOrEdit(bot, chatId, editMessageId, "Выберите услугу:", Keyboards.Services(services), ct);
    }

    private static async Task ShowMyAppointmentsAsync(ITelegramBotClient bot, BookingService booking, long chatId, int? editMessageId,
        CancellationToken ct, string prefix = "")
    {
        var items = await booking.GetUpcomingAsync(chatId, ct);
        if (items.Count == 0)
        {
            await SendOrEdit(bot, chatId, editMessageId, prefix + "У вас нет предстоящих записей.", null, ct);
            return;
        }
        var text = prefix + "Ваши записи:\n\n" + string.Join("\n", items.Select(a => $"• {Texts.DateTime(a.StartsAt)} — {a.Service.Name}"));
        await SendOrEdit(bot, chatId, editMessageId, text, Keyboards.MyAppointments(items), ct);
    }

    private static Task SendOrEdit(ITelegramBotClient bot, long chatId, int? messageId, string text, InlineKeyboardMarkup? kb, CancellationToken ct) =>
        messageId is { } id
            ? Edit(bot, chatId, id, text, kb, ct)
            : bot.SendMessage(chatId, text, replyMarkup: kb, cancellationToken: ct);

    private static async Task Edit(ITelegramBotClient bot, long chatId, int messageId, string text, InlineKeyboardMarkup? kb, CancellationToken ct)
    {
        try
        {
            await bot.EditMessageText(chatId, messageId, text, replyMarkup: kb, cancellationToken: ct);
        }
        catch (ApiRequestException ex) when (ex.Message.Contains("message is not modified"))
        {
            // Пользователь нажал ту же кнопку повторно — ничего не делаем.
        }
    }
}
