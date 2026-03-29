using EventService.Domain.Entities;
using EventService.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace EventService.Infrastructure.Persistence;

public sealed class AppDbContext : DbContext, IUnitOfWork
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Event> Events => Set<Event>();
    public DbSet<Zone> Zones => Set<Zone>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries<Event>())
        {
            if (entry.State == EntityState.Modified)
            {
                entry.Entity.RefreshRowVersion();
            }
            else if (entry.State == EntityState.Added && entry.Entity.RowVersion == Guid.Empty)
            {
                entry.Entity.RefreshRowVersion();
            }
        }

        return await base.SaveChangesAsync(cancellationToken);
    }
}
