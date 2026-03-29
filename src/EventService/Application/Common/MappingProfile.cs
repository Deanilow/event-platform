using AutoMapper;
using EventService.Application.DTOs;
using EventService.Domain.Entities;

namespace EventService.Application.Common;

public sealed class MappingProfile : Profile
{
    public MappingProfile()
    {
        CreateMap<Zone, ZoneDto>();
        CreateMap<Event, EventDto>()
            .ForMember(dest => dest.Status, opt => opt.MapFrom(src => src.Status.ToString()));
    }
}
