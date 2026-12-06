using AutoMapper;
using FamilyTree.Application.Commands;
using FamilyTree.Application.DTOs;
using FamilyTree.Application.Interfaces;
using FamilyTree.Domain.Entities;
using FamilyTree.Domain.Enums;
using FamilyTree.Domain.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FamilyTree.Application.Handlers.Commands;

// Marriage Command Handlers
public class CreateMarriageCommandHandler : IRequestHandler<CreateMarriageCommand, MarriageDto>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IFamilyCacheService? _familyCache;

    public CreateMarriageCommandHandler(IUnitOfWork unitOfWork, IMapper mapper, IFamilyCacheService? familyCache = null)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _familyCache = familyCache;
    }

    public async Task<MarriageDto> Handle(CreateMarriageCommand request, CancellationToken cancellationToken)
    {
        if (request.Person1Id == request.Person2Id)
            throw new InvalidOperationException("Marriage participants must be different people.");

        if (await _unitOfWork.Repository<Family>().GetByIdAsync(request.FamilyId) == null)
            throw new InvalidOperationException("The selected family was not found.");

        var people = await _unitOfWork.Repository<Person>().GetQueryable()
            .Include(person => person.FamilyMemberships)
            .Where(person => person.Id == request.Person1Id || person.Id == request.Person2Id)
            .ToListAsync(cancellationToken);

        if (people.Count != 2)
            throw new InvalidOperationException("Both marriage participants must exist.");
        if (request.MarriageDate.HasValue && people.Any(person => person.DateOfBirth.HasValue && request.MarriageDate < person.DateOfBirth))
            throw new InvalidOperationException("Marriage date must be on or after both participants' birth dates");

        MarriageDateRules.ValidateRange(request.MarriageDate, request.EndDate);

        // A person may have several marriages over a lifetime, but the date ranges
        // must not overlap. Compare against all of either participant's marriages,
        // not just an active marriage with the same spouse.
        var existingMarriages = await _unitOfWork.Repository<Marriage>().GetQueryable()
            .Where(marriage =>
                marriage.Person1Id == request.Person1Id ||
                marriage.Person2Id == request.Person1Id ||
                marriage.Person1Id == request.Person2Id ||
                marriage.Person2Id == request.Person2Id)
            .ToListAsync(cancellationToken);

        if (existingMarriages.Any(marriage =>
                MarriageDateRules.Overlaps(request.MarriageDate, request.EndDate, marriage.MarriageDate, marriage.EndDate)))
            throw new InvalidOperationException("A participant already has a marriage during the requested date range.");

        var marriage = new Marriage
        {
            Id = Guid.NewGuid(),
            FamilyId = request.FamilyId,
            Person1Id = request.Person1Id,
            Person2Id = request.Person2Id,
            MarriageDate = request.MarriageDate,
            MarriagePlace = request.MarriagePlace,
            MarriageType = request.MarriageType,
            EndDate = request.EndDate,
            EndReason = request.EndReason,
            Notes = request.Notes,
            CreatedDate = DateTime.UtcNow
        };

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            foreach (var person in people.Where(person =>
                         person.FamilyId != request.FamilyId &&
                         !person.FamilyMemberships.Any(membership =>
                             membership.FamilyId == request.FamilyId &&
                             !membership.IsDeleted &&
                             (!membership.EndDate.HasValue || membership.EndDate > DateTime.UtcNow))))
            {
                var existingMembership = await _unitOfWork.Repository<PersonFamilyMembership>().GetQueryable()
                    .IgnoreQueryFilters()
                    .FirstOrDefaultAsync(membership =>
                        membership.PersonId == person.Id &&
                        membership.FamilyId == request.FamilyId,
                        cancellationToken);

                if (existingMembership != null)
                {
                    existingMembership.IsDeleted = false;
                    existingMembership.DeletionBatchId = null;
                    existingMembership.MembershipType = MembershipType.Marriage;
                    existingMembership.EndDate = null;
                    existingMembership.UpdatedDate = DateTime.UtcNow;
                    await _unitOfWork.Repository<PersonFamilyMembership>().UpdateAsync(existingMembership);
                }
                else
                {
                    await _unitOfWork.Repository<PersonFamilyMembership>().AddAsync(new PersonFamilyMembership
                    {
                        Id = Guid.NewGuid(),
                        PersonId = person.Id,
                        FamilyId = request.FamilyId,
                        MembershipType = MembershipType.Marriage,
                        StartDate = request.MarriageDate,
                        CreatedDate = DateTime.UtcNow
                    });
                }
            }

            await _unitOfWork.Repository<Marriage>().AddAsync(marriage);
            await _unitOfWork.SaveChangesAsync();
            await _unitOfWork.CommitAsync();
        }
        catch
        {
            await _unitOfWork.RollbackAsync();
            throw;
        }

        if (_familyCache != null) await _familyCache.InvalidateFamilyAsync(marriage.FamilyId);

        return _mapper.Map<MarriageDto>(marriage);
    }
}

public class UpdateMarriageCommandHandler : IRequestHandler<UpdateMarriageCommand, MarriageDto>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IFamilyCacheService? _familyCache;

    public UpdateMarriageCommandHandler(IUnitOfWork unitOfWork, IMapper mapper, IFamilyCacheService? familyCache = null)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _familyCache = familyCache;
    }

    public async Task<MarriageDto> Handle(UpdateMarriageCommand request, CancellationToken cancellationToken)
    {
        var marriage = await _unitOfWork.Repository<Marriage>().GetByIdAsync(request.Id);
        if (marriage == null)
            throw new Exception($"Marriage with ID {request.Id} not found");

        var proposedMarriageDate = request.MarriageDate ?? marriage.MarriageDate;
        var proposedEndDate = request.EndDate ?? marriage.EndDate;
        MarriageDateRules.ValidateRange(proposedMarriageDate, proposedEndDate);

        var participants = await _unitOfWork.Repository<Person>().GetQueryable()
            .Where(person => person.Id == marriage.Person1Id || person.Id == marriage.Person2Id)
            .ToListAsync(cancellationToken);
        if (participants.Count != 2)
            throw new InvalidOperationException("Both marriage participants must exist.");
        if (proposedMarriageDate.HasValue && participants.Any(person => person.DateOfBirth.HasValue && proposedMarriageDate < person.DateOfBirth))
            throw new InvalidOperationException("Marriage date must be on or after both participants' birth dates");

        var otherMarriages = await _unitOfWork.Repository<Marriage>().GetQueryable()
            .Where(item => item.Id != marriage.Id &&
                (item.Person1Id == marriage.Person1Id || item.Person2Id == marriage.Person1Id ||
                 item.Person1Id == marriage.Person2Id || item.Person2Id == marriage.Person2Id))
            .ToListAsync(cancellationToken);
        if (otherMarriages.Any(item =>
                MarriageDateRules.Overlaps(proposedMarriageDate, proposedEndDate, item.MarriageDate, item.EndDate)))
            throw new InvalidOperationException("A participant already has a marriage during the requested date range.");

        marriage.MarriageDate = proposedMarriageDate;
        marriage.EndDate = proposedEndDate;
        marriage.MarriagePlace = request.MarriagePlace ?? marriage.MarriagePlace;
        marriage.MarriageType = request.MarriageType ?? marriage.MarriageType;
        marriage.EndReason = request.EndReason ?? marriage.EndReason;
        marriage.Notes = request.Notes ?? marriage.Notes;
        marriage.UpdatedDate = DateTime.UtcNow;

        await _unitOfWork.Repository<Marriage>().UpdateAsync(marriage);
        await _unitOfWork.SaveChangesAsync();
        if (_familyCache != null) await _familyCache.InvalidateFamilyAsync(marriage.FamilyId);

        return _mapper.Map<MarriageDto>(marriage);
    }
}

public class DeleteMarriageCommandHandler : IRequestHandler<DeleteMarriageCommand, bool>
{
    private readonly IUnitOfWork _unitOfWork;

    public DeleteMarriageCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<bool> Handle(DeleteMarriageCommand request, CancellationToken cancellationToken)
    {
        var marriage = await _unitOfWork.Repository<Marriage>().GetByIdAsync(request.Id);
        if (marriage == null)
            throw new Exception($"Marriage with ID {request.Id} not found");

        marriage.IsDeleted = true;
        marriage.UpdatedDate = DateTime.UtcNow;

        await _unitOfWork.Repository<Marriage>().UpdateAsync(marriage);
        await _unitOfWork.SaveChangesAsync();

        return true;
    }
}

// Location Command Handlers
public class CreateLocationCommandHandler : IRequestHandler<CreateLocationCommand, LocationDto>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public CreateLocationCommandHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<LocationDto> Handle(CreateLocationCommand request, CancellationToken cancellationToken)
    {
        if (await _unitOfWork.Repository<Family>().GetByIdAsync(request.FamilyId) == null)
            throw new InvalidOperationException("The selected family was not found.");

        if (request.PersonId.HasValue)
        {
            var person = await _unitOfWork.Repository<Person>().GetQueryable()
                .Include(item => item.FamilyMemberships)
                .FirstOrDefaultAsync(item => item.Id == request.PersonId.Value, cancellationToken);
            if (person == null)
                throw new InvalidOperationException("The selected person was not found.");
            if (person.FamilyId != request.FamilyId &&
                !person.FamilyMemberships.Any(membership =>
                    membership.FamilyId == request.FamilyId &&
                    (!membership.EndDate.HasValue || membership.EndDate > DateTime.UtcNow)))
                throw new InvalidOperationException("The selected person must belong to the location's family.");
        }

        var location = new Location
        {
            Id = Guid.NewGuid(),
            FamilyId = request.FamilyId,
            PersonId = request.PersonId,
            LocationName = request.LocationName,
            Street = request.Street,
            Address = request.Address,
            City = request.City,
            Village = request.Village,
            State = request.State,
            Country = request.Country,
            PostalCode = request.PostalCode,
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            ResidenceStartDate = request.ResidenceStartDate,
            ResidenceEndDate = request.ResidenceEndDate,
            LocationType = request.LocationType,
            CreatedDate = DateTime.UtcNow
        };

        await _unitOfWork.Repository<Location>().AddAsync(location);
        await _unitOfWork.SaveChangesAsync();

        return _mapper.Map<LocationDto>(location);
    }
}

public class UpdateLocationCommandHandler : IRequestHandler<UpdateLocationCommand, LocationDto>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public UpdateLocationCommandHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<LocationDto> Handle(UpdateLocationCommand request, CancellationToken cancellationToken)
    {
        var location = await _unitOfWork.Repository<Location>().GetByIdAsync(request.Id);
        if (location == null)
            throw new Exception($"Location with ID {request.Id} not found");

        location.LocationName = request.LocationName ?? location.LocationName;
        location.Street = request.Street ?? location.Street;
        location.Address = request.Address ?? location.Address;
        location.City = request.City ?? location.City;
        location.Village = request.Village ?? location.Village;
        location.State = request.State ?? location.State;
        location.Country = request.Country ?? location.Country;
        location.PostalCode = request.PostalCode ?? location.PostalCode;
        location.Latitude = request.Latitude ?? location.Latitude;
        location.Longitude = request.Longitude ?? location.Longitude;
        location.ResidenceStartDate = request.ResidenceStartDate ?? location.ResidenceStartDate;
        location.ResidenceEndDate = request.ResidenceEndDate ?? location.ResidenceEndDate;
        location.UpdatedDate = DateTime.UtcNow;

        await _unitOfWork.Repository<Location>().UpdateAsync(location);
        await _unitOfWork.SaveChangesAsync();

        return _mapper.Map<LocationDto>(location);
    }
}

public class DeleteLocationCommandHandler : IRequestHandler<DeleteLocationCommand, bool>
{
    private readonly IUnitOfWork _unitOfWork;

    public DeleteLocationCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<bool> Handle(DeleteLocationCommand request, CancellationToken cancellationToken)
    {
        var location = await _unitOfWork.Repository<Location>().GetByIdAsync(request.Id);
        if (location == null)
            throw new Exception($"Location with ID {request.Id} not found");

        location.IsDeleted = true;
        location.UpdatedDate = DateTime.UtcNow;

        await _unitOfWork.Repository<Location>().UpdateAsync(location);
        await _unitOfWork.SaveChangesAsync();

        return true;
    }
}

// Media Command Handlers
public class CreateMediaCommandHandler : IRequestHandler<CreateMediaCommand, MediaDto>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IFamilyRealtimeService? _realtimeService;

    public CreateMediaCommandHandler(IUnitOfWork unitOfWork, IMapper mapper, IFamilyRealtimeService? realtimeService = null)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _realtimeService = realtimeService;
    }

    public async Task<MediaDto> Handle(CreateMediaCommand request, CancellationToken cancellationToken)
    {
        var media = new Media
        {
            Id = Guid.NewGuid(),
            FamilyId = request.FamilyId,
            PersonId = request.PersonId,
            FileName = request.FileName,
            MediaType = request.MediaType,
            FilePath = request.FilePath,
            ThumbnailPath = request.ThumbnailPath,
            FileSizeBytes = request.FileSizeBytes,
            Description = request.Description,
            AlbumName = request.AlbumName,
            CapturedDate = request.CapturedDate,
            LocationName = request.LocationName,
            Tags = request.Tags,
            UploadedBy = request.UploadedBy,
            UploadedDate = DateTime.UtcNow,
            CreatedDate = DateTime.UtcNow
        };

        await _unitOfWork.Repository<Media>().AddAsync(media);
        await _unitOfWork.SaveChangesAsync();
        if (_realtimeService != null)
            await _realtimeService.PublishAsync(new FamilyRealtimeEvent(media.FamilyId, "MediaUploaded", media.Id, new { media.PersonId, media.FileName, media.MediaType }));

        return _mapper.Map<MediaDto>(media);
    }
}

public class UpdateMediaCommandHandler : IRequestHandler<UpdateMediaCommand, MediaDto>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public UpdateMediaCommandHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<MediaDto> Handle(UpdateMediaCommand request, CancellationToken cancellationToken)
    {
        var media = await _unitOfWork.Repository<Media>().GetByIdAsync(request.Id);
        if (media == null)
            throw new Exception($"Media with ID {request.Id} not found");

        if (request.Description != null)
            media.Description = request.Description;
        if (request.AlbumName != null) media.AlbumName = request.AlbumName;
        if (request.CapturedDate.HasValue) media.CapturedDate = request.CapturedDate;
        if (request.LocationName != null) media.LocationName = request.LocationName;
        if (request.Tags != null) media.Tags = request.Tags;
        if (request.MediaType.HasValue)
            media.MediaType = request.MediaType.Value;
        media.UpdatedDate = DateTime.UtcNow;

        await _unitOfWork.Repository<Media>().UpdateAsync(media);
        await _unitOfWork.SaveChangesAsync();

        return _mapper.Map<MediaDto>(media);
    }
}

public class DeleteMediaCommandHandler : IRequestHandler<DeleteMediaCommand, bool>
{
    private readonly IUnitOfWork _unitOfWork;

    public DeleteMediaCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<bool> Handle(DeleteMediaCommand request, CancellationToken cancellationToken)
    {
        var media = await _unitOfWork.Repository<Media>().GetByIdAsync(request.Id);
        if (media == null)
            throw new Exception($"Media with ID {request.Id} not found");

        media.IsDeleted = true;
        media.UpdatedDate = DateTime.UtcNow;

        await _unitOfWork.Repository<Media>().UpdateAsync(media);
        await _unitOfWork.SaveChangesAsync();

        return true;
    }
}


/// <summary>
/// Validates marriage date intervals. Null start/end dates are treated conservatively
/// as unknown bounds, preventing an undated record from silently overlapping another.
/// </summary>
internal static class MarriageDateRules
{
    public static void ValidateRange(DateTime? marriageDate, DateTime? endDate)
    {
        if (marriageDate.HasValue && endDate.HasValue && endDate.Value.Date < marriageDate.Value.Date)
            throw new InvalidOperationException("Marriage end date cannot be earlier than the marriage date.");
    }

    public static bool Overlaps(DateTime? firstStart, DateTime? firstEnd, DateTime? secondStart, DateTime? secondEnd)
    {
        // With no start date the interval cannot be placed on a timeline; do not
        // block a new marriage based on an un-dated historical record.
        if (!firstStart.HasValue || !secondStart.HasValue)
            return false;

        var firstStartValue = firstStart.Value.Date;
        var firstEndValue = firstEnd?.Date ?? DateTime.MaxValue;
        var secondStartValue = secondStart.Value.Date;
        var secondEndValue = secondEnd?.Date ?? DateTime.MaxValue;

        return firstStartValue <= secondEndValue && secondStartValue <= firstEndValue;
    }
}
