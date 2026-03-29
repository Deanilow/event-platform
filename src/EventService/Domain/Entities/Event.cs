using EventService.Domain.Exceptions;

namespace EventService.Domain.Entities;

public sealed class Event
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public DateTimeOffset Date { get; private set; }
    public string Location { get; private set; } = string.Empty;
    public EventStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public Guid RowVersion { get; private set; }

    private readonly List<Zone> _zones = new();
    public IReadOnlyCollection<Zone> Zones => _zones.AsReadOnly();

    private Event() { }

    public static Event Create(string name, DateTimeOffset date, string location)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("El nombre del evento es obligatorio.");
        if (date <= DateTimeOffset.UtcNow)
            throw new DomainException("La fecha del evento debe ser futura.");
        if (string.IsNullOrWhiteSpace(location))
            throw new DomainException("La ubicacion del evento es obligatoria.");

        return new Event
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            Date = date,
            Location = location.Trim(),
            Status = EventStatus.Draft,
            CreatedAt = DateTimeOffset.UtcNow,
            RowVersion = Guid.NewGuid()
        };
    }

    public void AddZone(string name, decimal price, int capacity)
    {
        if (Status == EventStatus.Published)
            throw new DomainException("Cannot add zones to a published event.");

        var zone = Zone.Create(Id, name, price, capacity);
        _zones.Add(zone);
    }

    public void Publish()
    {
        if (Status == EventStatus.Published)
            throw new DomainException("Event is already published.");
        if (_zones.Count == 0)
            throw new DomainException("Cannot publish an event without zones.");

        Status = EventStatus.Published;
    }

    public void RefreshRowVersion()
    {
        RowVersion = Guid.NewGuid();
    }
}

public enum EventStatus
{
    Draft = 0,
    Published = 1,
    Cancelled = 2
}
