using EventService.Domain.Entities;
using EventService.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EventService.Infrastructure.Persistence.Repositories;

public sealed class EventRepository : IEventRepository
{
    private readonly AppDbContext _context;

    public EventRepository(AppDbContext context) => _context = context;

    public async Task<Event?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await _context.Events
            .Include(e => e.Zones)
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public async Task<IEnumerable<Event>> GetAllAsync(CancellationToken cancellationToken = default)
        => await _context.Events
            .Include(e => e.Zones)
            .OrderByDescending(e => e.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(Event @event, CancellationToken cancellationToken = default)
        => await _context.Events.AddAsync(@event, cancellationToken);
}
