using AutoMapper;
using EventService.Application.DTOs;
using EventService.Application.Interfaces;
using EventService.Domain.Interfaces;
using MediatR;
using Serilog;

namespace EventService.Application.Queries.GetEvents;

public sealed class GetEventsQueryHandler : IRequestHandler<GetEventsQuery, IEnumerable<EventDto>>
{
    private const string CacheKey = "events:list";
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(5);

    private readonly IEventRepository _eventRepository;
    private readonly ICacheService _cacheService;
    private readonly IMapper _mapper;

    public GetEventsQueryHandler(
        IEventRepository eventRepository,
        ICacheService cacheService,
        IMapper mapper)
    {
        _eventRepository = eventRepository;
        _cacheService = cacheService;
        _mapper = mapper;
    }

    public async Task<IEnumerable<EventDto>> Handle(GetEventsQuery request, CancellationToken cancellationToken)
    {
        var cached = await _cacheService.GetAsync<IEnumerable<EventDto>>(CacheKey, cancellationToken);
        IEnumerable<EventDto> source;

        if (cached is not null)
        {
            Log.Information("Cache HIT para la clave {CacheKey}", CacheKey);
            source = cached;
        }
        else
        {
            Log.Information("Cache MISS para la clave {CacheKey}: consultando base de datos", CacheKey);

            var events = await _eventRepository.GetAllAsync(cancellationToken);
            var dtos = _mapper.Map<IEnumerable<EventDto>>(events).ToArray();

            await _cacheService.SetAsync(CacheKey, dtos, CacheTtl, cancellationToken);
            source = dtos;
        }

        var filtered = ApplyFilters(source, request).ToArray();

        Log.Information(
            "Busqueda de eventos aplicada. Nombre={Name} Ubicacion={Location} Estado={Status} Desde={FromDate} Hasta={ToDate} Zona={ZoneName} Resultados={Count}",
            request.Name,
            request.Location,
            request.Status,
            request.FromDate,
            request.ToDate,
            request.ZoneName,
            filtered.Length);

        return filtered;
    }

    private static IEnumerable<EventDto> ApplyFilters(IEnumerable<EventDto> source, GetEventsQuery request)
    {
        var query = source;

        if (!string.IsNullOrWhiteSpace(request.Name))
        {
            query = query.Where(eventItem =>
                eventItem.Name.Contains(request.Name.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(request.Location))
        {
            query = query.Where(eventItem =>
                eventItem.Location.Contains(request.Location.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            query = query.Where(eventItem =>
                eventItem.Status.Equals(request.Status.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        if (request.FromDate.HasValue)
        {
            query = query.Where(eventItem => eventItem.Date >= request.FromDate.Value);
        }

        if (request.ToDate.HasValue)
        {
            query = query.Where(eventItem => eventItem.Date <= request.ToDate.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.ZoneName))
        {
            query = query.Where(eventItem =>
                eventItem.Zones.Any(zone =>
                    zone.Name.Contains(request.ZoneName.Trim(), StringComparison.OrdinalIgnoreCase)));
        }

        return query;
    }
}
