using EventService.Domain.Entities;
using EventService.Domain.Exceptions;
using Xunit;

namespace EventService.Tests.Domain;

public sealed class EventTests
{
    [Fact]
    public void Create_ShouldTrimFields_AndStartAsDraft()
    {
        var date = DateTimeOffset.UtcNow.AddDays(10);

        var result = Event.Create("  Festival Andino  ", date, "  Bogota  ");

        Assert.Equal("Festival Andino", result.Name);
        Assert.Equal("Bogota", result.Location);
        Assert.Equal(EventStatus.Draft, result.Status);
        Assert.NotEqual(Guid.Empty, result.RowVersion);
    }

    [Fact]
    public void Publish_WithoutZones_ShouldThrowDomainException()
    {
        var eventItem = Event.Create("Evento sin zonas", DateTimeOffset.UtcNow.AddDays(5), "Medellin");

        var action = () => eventItem.Publish();

        var exception = Assert.Throws<DomainException>(action);
        Assert.Equal("Cannot publish an event without zones.", exception.Message);
    }

    [Fact]
    public void AddZone_ShouldAddValidZone()
    {
        var eventItem = Event.Create("Evento con zonas", DateTimeOffset.UtcNow.AddDays(5), "Cali");

        eventItem.AddZone("VIP", 150, 80);

        var zone = Assert.Single(eventItem.Zones);
        Assert.Equal("VIP", zone.Name);
        Assert.Equal(150, zone.Price);
        Assert.Equal(80, zone.Capacity);
    }
}
