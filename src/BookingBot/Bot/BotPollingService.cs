using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace BookingBot.Bot;

/// <summary>Получает обновления от Telegram через long polling.</summary>
public sealed class BotPollingService(ITelegramBotClient bot, UpdateHandler handler, ILogger<BotPollingService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var me = await bot.GetMe(stoppingToken);
        await bot.SetMyCommands(
        [
            new BotCommand { Command = "start", Description = "Главное меню" },
            new BotCommand { Command = "book", Description = "Записаться" },
            new BotCommand { Command = "my", Description = "Мои записи" },
        ], cancellationToken: stoppingToken);

        logger.LogInformation("Бот @{Username} запущен", me.Username);

        await bot.ReceiveAsync(handler, new ReceiverOptions
        {
            AllowedUpdates = [UpdateType.Message, UpdateType.CallbackQuery],
        }, stoppingToken);
    }
}
