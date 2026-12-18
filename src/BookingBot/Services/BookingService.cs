using BookingBot.Configuration;
using BookingBot.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace BookingBot.Services;

public enum BookingResult { Success, ServiceNotFound, SlotUnavailable }

public sealed class BookingService(BookingDbContext db, SalonClock clock, IOptions<BotOptions> options)
{
    private readonly BotOptions _opt = options.Value;

    public static readonly TimeSpan MinLeadTimeForReminder = TimeSpan.FromHours(3);

    /// <summary>Одна на процесс: BookingService создаётся заново на каждое обновление.</summary>
    private static readonly SemaphoreSlim BookingLock = new(1, 1);

    public Task<List<Service>> GetServicesAsync(CancellationToken ct = default) =>
        db.Services.Where(s => s.IsActive).OrderBy(s => s.Id).ToListAsync(ct);

    public Task<Service?> GetServiceAsync(int id, CancellationToken ct = default) =>
        db.Services.FirstOrDefaultAsync(s => s.Id == id && s.IsActive, ct);

    /// <summary>Рабочие дни, доступные для записи, начиная с сегодняшнего.</summary>
    public IReadOnlyList<DateOnly> GetBookableDates()
    {
        var today = clock.Today;
        return Enumerable.Range(0, Math.Max(_opt.BookingDaysAhead, 1))
            .Select(today.AddDays)
            .Where(d => !_opt.DaysOff.Contains(d.DayOfWeek))
            .ToList();
    }

    public async Task<List<DateTime>> GetFreeSlotsAsync(int serviceId, DateOnly date, CancellationToken ct = default)
    {
        var service = await GetServiceAsync(serviceId, ct);
        if (service is null || !GetBookableDates().Contains(date))
            return [];

        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = dayStart.AddDays(1);
        var busy = await db.Appointments
            .Where(a => !a.IsCancelled && a.StartsAt < dayEnd && a.EndsAt > dayStart)
            .Select(a => new { a.StartsAt, a.EndsAt })
            .ToListAsync(ct);

        var now = clock.Now;
        var duration = TimeSpan.FromMinutes(service.DurationMinutes);
        var step = TimeSpan.FromMinutes(Math.Max(_opt.SlotStepMinutes, 5));
        var close = date.ToDateTime(_opt.WorkdayEnd);
        var slots = new List<DateTime>();

        for (var start = date.ToDateTime(_opt.WorkdayStart); start + duration <= close; start += step)
        {
            var end = start + duration;
            if (start <= now) continue;
            if (busy.Any(b => start < b.EndsAt && end > b.StartsAt)) continue;
            slots.Add(start);
        }
        return slots;
    }

    public async Task<(BookingResult Result, Appointment? Appointment)> BookAsync(
        long chatId, string clientName, int serviceId, DateTime startsAt, CancellationToken ct = default)
    {
        var service = await GetServiceAsync(serviceId, ct);
        if (service is null)
            return (BookingResult.ServiceNotFound, null);

        // Проверка и сохранение идут под общей блокировкой: иначе два клиента,
        // одновременно подтвердившие одно время, оба прошли бы проверку.
        await BookingLock.WaitAsync(ct);
        try
        {
            return await BookLockedAsync(chatId, clientName, service, startsAt, ct);
        }
        finally
        {
            BookingLock.Release();
        }
    }

    private async Task<(BookingResult Result, Appointment? Appointment)> BookLockedAsync(
        long chatId, string clientName, Service service, DateTime startsAt, CancellationToken ct)
    {
        var serviceId = service.Id;

        // Повторная проверка: слот мог занять другой клиент, пока этот выбирал.
        var free = await GetFreeSlotsAsync(serviceId, DateOnly.FromDateTime(startsAt), ct);
        if (!free.Contains(startsAt))
            return (BookingResult.SlotUnavailable, null);

        var appointment = new Appointment
        {
            ChatId = chatId,
            ClientName = clientName,
            ServiceId = serviceId,
            Service = service,
            StartsAt = startsAt,
            EndsAt = startsAt.AddMinutes(service.DurationMinutes),
            CreatedAtUtc = clock.UtcNow,
            // Если визит совсем скоро, хватит подтверждения — отдельное напоминание не нужно.
            ReminderSent = startsAt - clock.Now < MinLeadTimeForReminder,
        };
        db.Appointments.Add(appointment);
        await db.SaveChangesAsync(ct);
        return (BookingResult.Success, appointment);
    }

    public Task<List<Appointment>> GetUpcomingAsync(long chatId, CancellationToken ct = default)
    {
        var now = clock.Now;
        return db.Appointments.Include(a => a.Service)
            .Where(a => a.ChatId == chatId && !a.IsCancelled && a.StartsAt > now)
            .OrderBy(a => a.StartsAt)
            .ToListAsync(ct);
    }

    public Task<Appointment?> GetOwnAsync(long chatId, int appointmentId, CancellationToken ct = default) =>
        db.Appointments.Include(a => a.Service)
            .FirstOrDefaultAsync(a => a.Id == appointmentId && a.ChatId == chatId && !a.IsCancelled, ct);

    /// <summary>Отменяет будущую запись клиента. Возвращает false, если запись не найдена или уже прошла.</summary>
    public async Task<bool> CancelAsync(long chatId, int appointmentId, CancellationToken ct = default)
    {
        var appointment = await GetOwnAsync(chatId, appointmentId, ct);
        if (appointment is null || appointment.StartsAt <= clock.Now)
            return false;

        appointment.IsCancelled = true;
        await db.SaveChangesAsync(ct);
        return true;
    }

    /// <summary>Записи, о которых пора напомнить: визит в пределах окна напоминания и напоминание ещё не отправлено.</summary>
    public Task<List<Appointment>> GetDueRemindersAsync(CancellationToken ct = default)
    {
        var now = clock.Now;
        var until = now.AddHours(_opt.ReminderHoursBefore);
        return db.Appointments.Include(a => a.Service)
            .Where(a => !a.IsCancelled && !a.ReminderSent && a.StartsAt > now && a.StartsAt <= until)
            .OrderBy(a => a.StartsAt)
            .ToListAsync(ct);
    }

    public async Task MarkReminderSentAsync(int appointmentId, CancellationToken ct = default)
    {
        await db.Appointments.Where(a => a.Id == appointmentId)
            .ExecuteUpdateAsync(u => u.SetProperty(a => a.ReminderSent, true), ct);
    }
}
