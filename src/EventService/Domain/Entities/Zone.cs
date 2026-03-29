namespace EventService.Domain.Entities;

public sealed class Zone
{
    public Guid Id { get; private set; }
    public Guid EventId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public decimal Price { get; private set; }
    public int Capacity { get; private set; }

    private Zone() { }

    public static Zone Create(Guid eventId, string name, decimal price, int capacity)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("El nombre de la zona es obligatorio.", nameof(name));
        if (price < 0)
            throw new ArgumentException("El precio no puede ser negativo.", nameof(price));
        if (capacity <= 0)
            throw new ArgumentException("La capacidad debe ser mayor que cero.", nameof(capacity));

        return new Zone
        {
            Id = Guid.NewGuid(),
            EventId = eventId,
            Name = name.Trim(),
            Price = price,
            Capacity = capacity
        };
    }
}
