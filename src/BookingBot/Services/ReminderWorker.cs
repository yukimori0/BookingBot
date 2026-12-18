using BookingBot.Bot;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Telegram.Bot;
using Telegram.Bot.Exceptions;

namespace BookingBot.Services;

/// <summary>Раз в минуту рассылает напоминания о предстоящих визитах.</summary>
public sealed class ReminderWorker(
    IServiceScopeFactory scopeFactory,
    ITelegramBotClient bot,
    ILogger<ReminderWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        do
        {
            try
            {
                await SendDueRemindersAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Ошибка рассылки напоминаний");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task SendDueRemindersAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var booking = scope.ServiceProvider.GetRequiredService<BookingService>();

        foreach (var a in await booking.GetDueRemindersAsync(ct))
        {
            try
            {
                await bot.SendMessage(a.ChatId,
                    $"🔔 Напоминание: {Texts.DateTime(a.StartsAt)} у вас запись — {a.Service.Name}.\n" +
                    "Если планы изменились, отмените запись в разделе «Мои записи».",
                    replyMarkup: Keyboards.MainMenu, cancellationToken: ct);
            }
            catch (ApiRequestException ex) when (ex.ErrorCode is 400 or 403)
            {
                // Пользователь заблокировал бота или чат недоступен — повторять бессмысленно.
                logger.LogWarning("Не удалось отправить напоминание по записи {Id}: {Error}", a.Id, ex.Message);
            }

            // Флаг сохраняется в БД, поэтому после перезапуска напоминание не придёт повторно.
            await booking.MarkReminderSentAsync(a.Id, ct);
        }
    }
}
