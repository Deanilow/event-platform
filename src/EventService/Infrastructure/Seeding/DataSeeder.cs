using EventService.Domain.Entities;
using EventService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace EventService.Infrastructure.Seeding;

public static class DataSeeder
{
    public static async Task SeedAsync(AppDbContext context)
    {
        if (await context.Events.AnyAsync())
        {
            Log.Information("Seed omitido: la base de datos ya contiene eventos");
            return;
        }

        Log.Information("Insertando eventos demo...");

        var event1 = Event.Create(
            "Tech Summit 2025",
            DateTimeOffset.UtcNow.AddMonths(3),
            "Centro de Convenciones Lima, Peru"
        );
        event1.AddZone("VIP", 299.99m, 100);
        event1.AddZone("General", 99.99m, 500);
        event1.AddZone("Early Bird", 69.99m, 200);
        event1.Publish();

        var event2 = Event.Create(
            "DevFest Latam 2025",
            DateTimeOffset.UtcNow.AddMonths(5),
            "Auditorio Nacional, Ciudad de Mexico"
        );
        event2.AddZone("Platinum", 499.00m, 50);
        event2.AddZone("Gold", 199.00m, 150);
        event2.AddZone("Silver", 79.00m, 400);
        event2.Publish();

        await context.Events.AddRangeAsync(event1, event2);
        await context.SaveChangesAsync();

        Log.Information("Seed completado: se crearon 2 eventos demo");
    }
}
