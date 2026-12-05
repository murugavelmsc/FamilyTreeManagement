using AutoMapper;
using FamilyTree.Application.DTOs;
using FamilyTree.Application.Queries;
using FamilyTree.Domain.Entities;
using FamilyTree.Domain.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FamilyTree.Application.Handlers.Queries;

// Marriage Query Handlers
public class GetMarriageByIdQueryHandler : IRequestHandler<GetMarriageByIdQuery, MarriageDto?>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetMarriageByIdQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<MarriageDto?> Handle(GetMarriageByIdQuery request, CancellationToken cancellationToken)
    {
        var marriage = await _unitOfWork.Repository<Marriage>().GetByIdAsync(request.Id);
        return marriage == null ? null : _mapper.Map<MarriageDto>(marriage);
    }
}

public class GetMarriagesByFamilyQueryHandler : IRequestHandler<GetMarriagesByFamilyQuery, IEnumerable<MarriageDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetMarriagesByFamilyQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<IEnumerable<MarriageDto>> Handle(GetMarriagesByFamilyQuery request, CancellationToken cancellationToken)
    {
        var marriages = await _unitOfWork.Repository<Marriage>()
            .FindAsync(m => m.FamilyId == request.FamilyId && !m.IsDeleted, cancellationToken);
        return _mapper.Map<IEnumerable<MarriageDto>>(marriages);
    }
}

public class GetMarriagesByPersonQueryHandler : IRequestHandler<GetMarriagesByPersonQuery, IEnumerable<MarriageDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetMarriagesByPersonQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<IEnumerable<MarriageDto>> Handle(GetMarriagesByPersonQuery request, CancellationToken cancellationToken)
    {
        var marriages = await _unitOfWork.Repository<Marriage>()
            .FindAsync(m => (m.Person1Id == request.PersonId || m.Person2Id == request.PersonId) && !m.IsDeleted, cancellationToken);
        return _mapper.Map<IEnumerable<MarriageDto>>(marriages);
    }
}

public class GetSpouseQueryHandler : IRequestHandler<GetSpouseQuery, PersonDto?>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetSpouseQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<PersonDto?> Handle(GetSpouseQuery request, CancellationToken cancellationToken)
    {
        var marriages = await _unitOfWork.Repository<Marriage>()
            .FindAsync(m => 
                (m.Person1Id == request.PersonId || m.Person2Id == request.PersonId) &&
                !m.IsDeleted &&
                (request.AsOfDate == null || (m.MarriageDate <= request.AsOfDate && (m.EndDate == null || m.EndDate > request.AsOfDate))),
                cancellationToken);

        var marriage = marriages.FirstOrDefault();
        if (marriage == null)
            return null;

        var spouseId = marriage.Person1Id == request.PersonId ? marriage.Person2Id : marriage.Person1Id;
        var spouse = await _unitOfWork.Repository<Person>().GetByIdAsync(spouseId);
        return spouse == null ? null : _mapper.Map<PersonDto>(spouse);
    }
}

// Location Query Handlers
public class GetLocationByIdQueryHandler : IRequestHandler<GetLocationByIdQuery, LocationDto?>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetLocationByIdQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<LocationDto?> Handle(GetLocationByIdQuery request, CancellationToken cancellationToken)
    {
        var location = await _unitOfWork.Repository<Location>().GetByIdAsync(request.Id);
        return location == null ? null : _mapper.Map<LocationDto>(location);
    }
}

public class GetLocationsByPersonQueryHandler : IRequestHandler<GetLocationsByPersonQuery, IEnumerable<LocationDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetLocationsByPersonQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<IEnumerable<LocationDto>> Handle(GetLocationsByPersonQuery request, CancellationToken cancellationToken)
    {
        var locations = await _unitOfWork.Repository<Location>()
            .FindAsync(l => l.PersonId == request.PersonId && !l.IsDeleted, cancellationToken);
        return _mapper.Map<IEnumerable<LocationDto>>(locations);
    }
}

public class GetLocationsByTypeQueryHandler : IRequestHandler<GetLocationsByTypeQuery, IEnumerable<LocationDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetLocationsByTypeQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<IEnumerable<LocationDto>> Handle(GetLocationsByTypeQuery request, CancellationToken cancellationToken)
    {
        var locations = await _unitOfWork.Repository<Location>()
            .FindAsync(l => l.FamilyId == request.FamilyId &&
                           l.LocationType == request.LocationType &&
                           !l.IsDeleted, cancellationToken);
        return _mapper.Map<IEnumerable<LocationDto>>(locations);
    }
}

public class GetFamilyMigrationMapQueryHandler : IRequestHandler<GetFamilyMigrationMapQuery, IEnumerable<LocationDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetFamilyMigrationMapQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<IEnumerable<LocationDto>> Handle(GetFamilyMigrationMapQuery request, CancellationToken cancellationToken)
    {
        var locations = await _unitOfWork.Repository<Location>()
            .FindAsync(l => l.FamilyId == request.FamilyId &&
                           l.Latitude.HasValue && l.Longitude.HasValue &&
                           !l.IsDeleted, cancellationToken);

        return _mapper.Map<IEnumerable<LocationDto>>(
            locations.OrderBy(l => l.ResidenceStartDate ?? DateTime.MinValue).ToList());
    }
}

// Media Query Handlers
public class GetMediaByIdQueryHandler : IRequestHandler<GetMediaByIdQuery, MediaDto?>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetMediaByIdQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<MediaDto?> Handle(GetMediaByIdQuery request, CancellationToken cancellationToken)
    {
        var media = await _unitOfWork.Repository<Media>().GetByIdAsync(request.Id);
        if (media != null)
            media.ViewCount++;

        return media == null ? null : _mapper.Map<MediaDto>(media);
    }
}

public class GetMediaByFamilyQueryHandler : IRequestHandler<GetMediaByFamilyQuery, IEnumerable<MediaDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetMediaByFamilyQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<IEnumerable<MediaDto>> Handle(GetMediaByFamilyQuery request, CancellationToken cancellationToken)
    {
        var query = _unitOfWork.Repository<Media>().GetQueryable()
            .Where(m => m.FamilyId == request.FamilyId && !m.IsDeleted)
            .OrderByDescending(m => m.UploadedDate);

        var pageNumber = request.PageNumber <= 0 ? 1 : request.PageNumber;
        var pageSize = request.PageSize <= 0 ? 20 : Math.Min(request.PageSize, 100);

        var media = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return _mapper.Map<IEnumerable<MediaDto>>(media);
    }
}

public class GetMediaByPersonQueryHandler : IRequestHandler<GetMediaByPersonQuery, IEnumerable<MediaDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetMediaByPersonQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<IEnumerable<MediaDto>> Handle(GetMediaByPersonQuery request, CancellationToken cancellationToken)
    {
        var media = await _unitOfWork.Repository<Media>()
            .FindAsync(m => m.PersonId == request.PersonId && !m.IsDeleted, cancellationToken);
        return _mapper.Map<IEnumerable<MediaDto>>(media);
    }
}

public class GetMediaByTypeQueryHandler : IRequestHandler<GetMediaByTypeQuery, IEnumerable<MediaDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetMediaByTypeQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<IEnumerable<MediaDto>> Handle(GetMediaByTypeQuery request, CancellationToken cancellationToken)
    {
        var media = await _unitOfWork.Repository<Media>()
            .FindAsync(m => m.FamilyId == request.FamilyId && m.MediaType == request.MediaType && !m.IsDeleted, cancellationToken);
        return _mapper.Map<IEnumerable<MediaDto>>(media);
    }
}
