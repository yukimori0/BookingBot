using Microsoft.EntityFrameworkCore;

namespace BookingBot.Data;

public sealed class BookingDbContext(DbContextOptions<BookingDbContext> options) : DbContext(options)
{
    public DbSet<Service> Services => Set<Service>();
    public DbSet<Appointment> Appointments => Set<Appointment>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Service>(e =>
        {
            e.Property(s => s.Name).HasMaxLength(100);
            e.Property(s => s.Price).HasConversion<double>();
            e.HasData(
                new Service { Id = 1, Name = "Стрижка", DurationMinutes = 60, Price = 1500 },
                new Service { Id = 2, Name = "Окрашивание", DurationMinutes = 120, Price = 4000 },
                new Service { Id = 3, Name = "Маникюр", DurationMinutes = 90, Price = 2000 });
        });

        b.Entity<Appointment>(e =>
        {
            e.Property(a => a.ClientName).HasMaxLength(200);
            e.HasIndex(a => a.StartsAt);
            e.HasIndex(a => a.ChatId);
        });
    }
}
