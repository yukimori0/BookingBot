using BookingBot.Bot;
using BookingBot.Configuration;
using BookingBot.Data;
using BookingBot.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Telegram.Bot;

var builder = Host.CreateApplicationBuilder(args);

// Локальный файл с токеном (в .gitignore) и переменные окружения перекрывают appsettings.json.
builder.Configuration
    .AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: false)
    .AddEnvironmentVariables();

builder.Services.AddOptions<BotOptions>()
    .Bind(builder.Configuration.GetSection(BotOptions.Section))
    .Validate(o => !string.IsNullOrWhiteSpace(o.Token),
        "Не задан токен бота: заполните appsettings.Local.json или переменную окружения Bot__Token")
    .ValidateOnStart();

builder.Services.AddDbContext<BookingDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("Default") ?? "Data Source=bookingbot.db"));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ITelegramBotClient>(sp =>
    new TelegramBotClient(sp.GetRequiredService<IOptions<BotOptions>>().Value.Token));

builder.Services.AddSingleton<SalonClock>();
builder.Services.AddScoped<BookingService>();
builder.Services.AddSingleton<UpdateHandler>();
builder.Services.AddHostedService<BotPollingService>();
builder.Services.AddHostedService<ReminderWorker>();

var host = builder.Build();

using (var scope = host.Services.CreateScope())
{
    // Создаёт файл БД и начальные услуги при первом запуске.
    await scope.ServiceProvider.GetRequiredService<BookingDbContext>().Database.EnsureCreatedAsync();
}

await host.RunAsync();
