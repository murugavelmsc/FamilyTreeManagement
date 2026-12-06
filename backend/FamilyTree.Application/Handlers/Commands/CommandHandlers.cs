using AutoMapper;
using FamilyTree.Application.Authorization;
using FamilyTree.Application.Commands;
using FamilyTree.Application.DTOs;
using FamilyTree.Application.Interfaces;
using FamilyTree.Application.Rules;
using FamilyTree.Domain.Entities;
using FamilyTree.Domain.Enums;
using FamilyTree.Domain.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace FamilyTree.Application.Handlers.Commands;

// Family Command Handlers
public class CreateFamilyCommandHandler : IRequestHandler<CreateFamilyCommand, FamilyDto>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ICurrentUserService? _currentUserService;

    public CreateFamilyCommandHandler(IUnitOfWork unitOfWork, IMapper mapper, ICurrentUserService? currentUserService = null)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _currentUserService = currentUserService;
    }

    public async Task<FamilyDto> Handle(CreateFamilyCommand request, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(_currentUserService?.UserId, out var ownerId) || ownerId == Guid.Empty)
            throw new UnauthorizedAccessException("An authenticated user is required to create a family.");

        var family = new Family
        {
            Id = Guid.NewGuid(),
            FamilyName = request.FamilyName.Trim(),
            Description = request.Description,
            FamilyCode = string.IsNullOrWhiteSpace(request.FamilyCode)
                ? $"FAM-{Guid.NewGuid():N}"[..16].ToUpperInvariant()
                : request.FamilyCode.Trim().ToUpperInvariant(),
            Origin = request.Origin,
            Country = request.Country,
            Region = request.Region,
            IsPrivate = request.IsPrivate,
            TimeZoneId = request.TimeZoneId,
            OwnerId = ownerId,
            CreatedDate = DateTime.UtcNow
        };

        await _unitOfWork.Repository<Family>().AddAsync(family);
        await _unitOfWork.Repository<FamilySharing>().AddAsync(new FamilySharing
        {
            Id = Guid.NewGuid(),
            FamilyId = family.Id,
            SharedWithUserId = family.OwnerId,
            AccessLevel = FamilyAccessLevel.FamilyOwner,
            SharedDate = family.CreatedDate,
            CreatedDate = family.CreatedDate
        });
        await _unitOfWork.SaveChangesAsync();

        return _mapper.Map<FamilyDto>(family);
    }
}

public class UpdateFamilyCommandHandler : IRequestHandler<UpdateFamilyCommand, FamilyDto>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IFamilyCacheService? _familyCache;

    public UpdateFamilyCommandHandler(IUnitOfWork unitOfWork, IMapper mapper, IFamilyCacheService? familyCache = null)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _familyCache = familyCache;
    }

    public async Task<FamilyDto> Handle(UpdateFamilyCommand request, CancellationToken cancellationToken)
    {
        var family = await _unitOfWork.Repository<Family>().GetByIdAsync(request.Id);
        if (family == null)
            throw new Exception($"Family with ID {request.Id} not found");

        family.FamilyName = request.FamilyName.Trim();
        family.Description = request.Description;
        if (!string.IsNullOrWhiteSpace(request.FamilyCode))
            family.FamilyCode = request.FamilyCode.Trim().ToUpperInvariant();
        family.Origin = request.Origin;
        family.Country = request.Country;
        family.Region = request.Region;
        family.IsPrivate = request.IsPrivate;
        if (request.TimeZoneId != null)
            family.TimeZoneId = request.TimeZoneId;
        family.UpdatedDate = DateTime.UtcNow;

        await _unitOfWork.Repository<Family>().UpdateAsync(family);
        await _unitOfWork.SaveChangesAsync();
        if (_familyCache != null)
            await _familyCache.InvalidateFamilyAsync(family.Id, cancellationToken);

        return _mapper.Map<FamilyDto>(family);
    }
}

public class DeleteFamilyCommandHandler : IRequestHandler<DeleteFamilyCommand, bool>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IFamilyCacheService? _familyCache;
    private readonly ICurrentUserService? _currentUserService;

    public DeleteFamilyCommandHandler(
        IUnitOfWork unitOfWork,
        IFamilyCacheService? familyCache = null,
        ICurrentUserService? currentUserService = null)
    {
        _unitOfWork = unitOfWork;
        _familyCache = familyCache;
        _currentUserService = currentUserService;
    }

    public async Task<bool> Handle(DeleteFamilyCommand request, CancellationToken cancellationToken)
    {
        var family = await _unitOfWork.Repository<Family>().GetQueryable()
            .FirstOrDefaultAsync(item => item.Id == request.Id, cancellationToken);
        if (family == null)
            throw new KeyNotFoundException($"Family with ID {request.Id} not found");

        EnsureFamilyOwnerOrPlatformAdmin(family);

        var batchId = Guid.NewGuid();
        var people = await _unitOfWork.Repository<Person>().GetQueryable()
            .Where(person => person.FamilyId == family.Id)
            .ToListAsync(cancellationToken);
        var personIds = people.Select(person => person.Id).ToHashSet();
        var otherFamilyMembershipExists = await _unitOfWork.Repository<PersonFamilyMembership>().GetQueryable()
            .AnyAsync(membership => personIds.Contains(membership.PersonId) && membership.FamilyId != family.Id, cancellationToken);
        if (otherFamilyMembershipExists)
            throw new InvalidOperationException("Reassign each person's primary family before deleting this family.");

        foreach (var person in people)
            await PersonLifecycleDeletion.DeletePersonRecordsAsync(_unitOfWork, person, batchId, cancellationToken);

        await PersonLifecycleDeletion.DeleteWhereAsync<FamilySharing>(
            _unitOfWork, item => item.FamilyId == family.Id, batchId, cancellationToken);
        await PersonLifecycleDeletion.DeleteWhereAsync<Marriage>(
            _unitOfWork, item => item.FamilyId == family.Id, batchId, cancellationToken);
        await PersonLifecycleDeletion.DeleteWhereAsync<FamilyEvent>(
            _unitOfWork, item => item.FamilyId == family.Id, batchId, cancellationToken);
        await PersonLifecycleDeletion.DeleteWhereAsync<Media>(
            _unitOfWork, item => item.FamilyId == family.Id, batchId, cancellationToken);
        await PersonLifecycleDeletion.DeleteWhereAsync<PersonFamilyMembership>(
            _unitOfWork, item => item.FamilyId == family.Id, batchId, cancellationToken);

        family.IsDeleted = true;
        family.DeletionBatchId = batchId;
        family.UpdatedDate = DateTime.UtcNow;

        await _unitOfWork.Repository<Family>().UpdateAsync(family);
        await _unitOfWork.SaveChangesAsync();
        if (_familyCache != null)
            await _familyCache.InvalidateFamilyAsync(family.Id, cancellationToken);

        return true;
    }

    private void EnsureFamilyOwnerOrPlatformAdmin(Family family)
    {
        if (_currentUserService?.IsPlatformAdmin == true)
            return;

        if (!Guid.TryParse(_currentUserService?.UserId, out var userId) || family.OwnerId != userId)
            throw new AccessDeniedException("Only the family owner or a platform Admin can delete or restore this family.");
    }
}

public class TransferFamilyOwnershipCommandHandler : IRequestHandler<TransferFamilyOwnershipCommand, bool>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService? _currentUserService;
    private readonly IFamilyCacheService? _familyCache;

    public TransferFamilyOwnershipCommandHandler(
        IUnitOfWork unitOfWork,
        ICurrentUserService? currentUserService = null,
        IFamilyCacheService? familyCache = null)
    {
        _unitOfWork = unitOfWork;
        _currentUserService = currentUserService;
        _familyCache = familyCache;
    }

    public async Task<bool> Handle(TransferFamilyOwnershipCommand request, CancellationToken cancellationToken)
    {
        var family = await _unitOfWork.Repository<Family>().GetQueryable()
            .FirstOrDefaultAsync(item => item.Id == request.Id, cancellationToken);
        if (family == null)
            throw new KeyNotFoundException($"Family with ID {request.Id} not found.");
        if (request.NewOwnerId == Guid.Empty || request.NewOwnerId == family.OwnerId)
            throw new InvalidOperationException("Choose a different user as the new family owner.");
        if (_currentUserService?.IsPlatformAdmin != true &&
            (!Guid.TryParse(_currentUserService?.UserId, out var currentUserId) || currentUserId != family.OwnerId))
            throw new AccessDeniedException("Only the family owner or a platform Admin can transfer ownership.");

        var newOwner = await _unitOfWork.Repository<User>().GetQueryable()
            .FirstOrDefaultAsync(user => user.Id == request.NewOwnerId && user.IsActive, cancellationToken);
        if (newOwner == null)
            throw new KeyNotFoundException("The new owner must be an active user.");

        var oldOwnerId = family.OwnerId;
        var oldOwnerSharing = await GetOrRestoreSharingAsync(family.Id, oldOwnerId, cancellationToken);
        oldOwnerSharing.AccessLevel = FamilyAccessLevel.FamilyAdmin;
        oldOwnerSharing.ExpiryDate = null;

        var newOwnerSharing = await GetOrRestoreSharingAsync(family.Id, request.NewOwnerId, cancellationToken);
        newOwnerSharing.AccessLevel = FamilyAccessLevel.FamilyOwner;
        newOwnerSharing.ExpiryDate = null;

        family.OwnerId = request.NewOwnerId;
        family.UpdatedDate = DateTime.UtcNow;
        await _unitOfWork.Repository<Family>().UpdateAsync(family);
        await _unitOfWork.SaveChangesAsync();
        if (_familyCache != null)
            await _familyCache.InvalidateFamilyAsync(family.Id, cancellationToken);

        return true;
    }

    private async Task<FamilySharing> GetOrRestoreSharingAsync(
        Guid familyId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var sharing = await _unitOfWork.Repository<FamilySharing>().GetQueryable().IgnoreQueryFilters()
            .FirstOrDefaultAsync(item => item.FamilyId == familyId && item.SharedWithUserId == userId, cancellationToken);
        if (sharing == null)
        {
            sharing = new FamilySharing
            {
                Id = Guid.NewGuid(),
                FamilyId = familyId,
                SharedWithUserId = userId,
                SharedDate = DateTime.UtcNow,
                CreatedDate = DateTime.UtcNow
            };
            await _unitOfWork.Repository<FamilySharing>().AddAsync(sharing);
        }
        else
        {
            sharing.IsDeleted = false;
            sharing.DeletionBatchId = null;
            sharing.UpdatedDate = DateTime.UtcNow;
        }

        return sharing;
    }
}

public class RestoreFamilyCommandHandler : IRequestHandler<RestoreFamilyCommand, bool>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IFamilyCacheService? _familyCache;
    private readonly ICurrentUserService? _currentUserService;

    public RestoreFamilyCommandHandler(
        IUnitOfWork unitOfWork,
        IFamilyCacheService? familyCache = null,
        ICurrentUserService? currentUserService = null)
    {
        _unitOfWork = unitOfWork;
        _familyCache = familyCache;
        _currentUserService = currentUserService;
    }

    public async Task<bool> Handle(RestoreFamilyCommand request, CancellationToken cancellationToken)
    {
        var family = await _unitOfWork.Repository<Family>().GetQueryable().IgnoreQueryFilters()
            .FirstOrDefaultAsync(item => item.Id == request.Id, cancellationToken);
        if (family == null)
            throw new KeyNotFoundException($"Family with ID {request.Id} not found.");
        if (!family.IsDeleted || !family.DeletionBatchId.HasValue)
            throw new InvalidOperationException("The family has no deletion batch to restore.");
        if (_currentUserService?.IsPlatformAdmin != true &&
            (!Guid.TryParse(_currentUserService?.UserId, out var userId) || family.OwnerId != userId))
            throw new AccessDeniedException("Only the family owner or a platform Admin can delete or restore this family.");

        var batchId = family.DeletionBatchId.Value;
        await PersonLifecycleDeletion.RestoreBatchAsync(_unitOfWork, batchId, cancellationToken);
        family.IsDeleted = false;
        family.DeletionBatchId = null;
        family.UpdatedDate = DateTime.UtcNow;
        await _unitOfWork.Repository<Family>().UpdateAsync(family);
        await _unitOfWork.SaveChangesAsync();
        if (_familyCache != null)
            await _familyCache.InvalidateFamilyAsync(family.Id, cancellationToken);

        return true;
    }
}

// Person Command Handlers
public class CreatePersonCommandHandler : IRequestHandler<CreatePersonCommand, PersonDto>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IFamilyRealtimeService? _realtimeService;
    private readonly IFamilyCacheService? _familyCache;

    public CreatePersonCommandHandler(IUnitOfWork unitOfWork, IMapper mapper, IFamilyRealtimeService? realtimeService = null, IFamilyCacheService? familyCache = null)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _realtimeService = realtimeService;
        _familyCache = familyCache;
    }

    public async Task<PersonDto> Handle(CreatePersonCommand request, CancellationToken cancellationToken)
    {
        var duplicateCount = await PersonLifecycleRules.FindDuplicateCountAsync(
            _unitOfWork,
            request.FamilyId,
            request.FirstName,
            request.LastName,
            request.DateOfBirth,
            request.DateOfBirthPrecision,
            cancellationToken: cancellationToken);
        if (duplicateCount > 0 && !request.ConfirmPossibleDuplicate)
            throw new PossibleDuplicatePersonException(duplicateCount);

        var person = new Person
        {
            Id = Guid.NewGuid(),
            FamilyId = request.FamilyId,
            BirthFamilyId = request.BirthFamilyId ?? request.FamilyId,
            OriginalFamilyId = request.OriginalFamilyId ?? request.BirthFamilyId ?? request.FamilyId,
            FirstName = request.FirstName,
            MiddleName = request.MiddleName,
            LastName = request.LastName,
            Gender = request.Gender,
            DateOfBirth = request.DateOfBirth,
            DateOfBirthPrecision = request.DateOfBirth.HasValue ? request.DateOfBirthPrecision : DatePrecision.Unknown,
            PlaceOfBirth = request.PlaceOfBirth,
            DateOfDeath = request.DateOfDeath,
            DateOfDeathPrecision = request.DateOfDeath.HasValue ? request.DateOfDeathPrecision : DatePrecision.Unknown,
            IsDeceased = request.IsDeceased || request.DateOfDeath.HasValue,
            PlaceOfDeath = request.PlaceOfDeath,
            Biography = request.Biography,
            Occupation = request.Occupation,
            Education = request.Education,
            Notes = request.Notes,
            Email = request.Email,
            Phone = request.Phone,
                ProfileImage = request.Photo ?? request.ProfileImage,
            IsAlive = !request.IsDeceased && !request.DateOfDeath.HasValue,
            Visibility = request.Visibility,
            HideDateOfBirth = request.HideDateOfBirth,
            HidePhone = request.HidePhone,
            HideEmail = request.HideEmail,
            HideAddress = request.HideAddress,
            HideDocuments = request.HideDocuments,
            HideProfile = request.HideProfile,
            CreatedDate = DateTime.UtcNow
        };

        await _unitOfWork.Repository<Person>().AddAsync(person);
        await _unitOfWork.Repository<PersonFamilyMembership>().AddAsync(new PersonFamilyMembership
        {
            Id = Guid.NewGuid(),
            PersonId = person.Id,
            FamilyId = person.FamilyId,
            IsPrimary = true,
            MembershipType = MembershipType.Lineage,
            CreatedDate = person.CreatedDate
        });
        await _unitOfWork.SaveChangesAsync();
        if (_familyCache != null) await _familyCache.InvalidateFamilyAsync(person.FamilyId);
        if (_realtimeService != null)
            await _realtimeService.PublishAsync(new FamilyRealtimeEvent(person.FamilyId, "PersonCreated", person.Id, new { person.DisplayName }));

        return _mapper.Map<PersonDto>(person);
    }
}

public class UpdatePersonCommandHandler : IRequestHandler<UpdatePersonCommand, PersonDto>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IFamilyRealtimeService? _realtimeService;
    private readonly IFamilyCacheService? _familyCache;
    private readonly IFamilyAccessService? _familyAccessService;
    private readonly ICurrentUserService? _currentUserService;

    public UpdatePersonCommandHandler(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        IFamilyRealtimeService? realtimeService = null,
        IFamilyCacheService? familyCache = null,
        IFamilyAccessService? familyAccessService = null,
        ICurrentUserService? currentUserService = null)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _realtimeService = realtimeService;
        _familyCache = familyCache;
        _familyAccessService = familyAccessService;
        _currentUserService = currentUserService;
    }

    public async Task<PersonDto> Handle(UpdatePersonCommand request, CancellationToken cancellationToken)
    {
        var person = await _unitOfWork.Repository<Person>().GetByIdAsync(request.Id);
        if (person == null)
            throw new Exception($"Person with ID {request.Id} not found");

        var previousFamilyId = person.FamilyId;
        var targetFamilyId = request.FamilyId ?? person.FamilyId;
        if (targetFamilyId != person.FamilyId)
        {
            var targetFamily = await _unitOfWork.Repository<Family>().GetByIdAsync(targetFamilyId);
            if (targetFamily == null)
                throw new KeyNotFoundException($"Family with ID {targetFamilyId} not found.");
            if (!await CanEditTargetFamilyAsync(targetFamilyId, cancellationToken))
                throw new AccessDeniedException("You do not have edit access to the target family.");

            var memberships = await _unitOfWork.Repository<PersonFamilyMembership>().GetQueryable()
                .Where(membership => membership.PersonId == person.Id)
                .ToListAsync(cancellationToken);
            var targetMembership = memberships.FirstOrDefault(membership => membership.FamilyId == targetFamilyId);
            if (targetMembership == null)
            {
                targetMembership = new PersonFamilyMembership
                {
                    Id = Guid.NewGuid(),
                    PersonId = person.Id,
                    FamilyId = targetFamilyId,
                    MembershipType = MembershipType.Lineage,
                    CreatedDate = DateTime.UtcNow
                };
                await _unitOfWork.Repository<PersonFamilyMembership>().AddAsync(targetMembership);
            }

            foreach (var membership in memberships)
                membership.IsPrimary = membership.Id == targetMembership.Id;
            targetMembership.IsPrimary = true;
            person.FamilyId = targetFamilyId;
        }
        else
        {
            await EnsurePrimaryMembershipAsync(person, cancellationToken);
        }

        var duplicateCount = await PersonLifecycleRules.FindDuplicateCountAsync(
            _unitOfWork,
            targetFamilyId,
            request.FirstName,
            request.LastName,
            request.DateOfBirth,
            request.DateOfBirthPrecision,
            person.Id,
            cancellationToken);
        if (duplicateCount > 0 && !request.ConfirmPossibleDuplicate)
            throw new PossibleDuplicatePersonException(duplicateCount);

        person.BirthFamilyId = request.BirthFamilyId ?? person.BirthFamilyId ?? person.FamilyId;
        person.OriginalFamilyId = request.OriginalFamilyId ?? person.OriginalFamilyId ?? person.BirthFamilyId ?? person.FamilyId;
        person.FirstName = request.FirstName;
        person.MiddleName = request.MiddleName;
        person.LastName = request.LastName;
        person.Gender = request.Gender;
        person.DateOfBirth = request.DateOfBirth;
        person.DateOfBirthPrecision = request.DateOfBirth.HasValue ? request.DateOfBirthPrecision : DatePrecision.Unknown;
        person.PlaceOfBirth = request.PlaceOfBirth;
        person.DateOfDeath = request.DateOfDeath;
        person.DateOfDeathPrecision = request.DateOfDeath.HasValue ? request.DateOfDeathPrecision : DatePrecision.Unknown;
        person.IsDeceased = request.IsDeceased || request.DateOfDeath.HasValue;
        person.PlaceOfDeath = request.PlaceOfDeath;
        person.Biography = request.Biography;
        person.Occupation = request.Occupation;
        person.Education = request.Education;
        person.Notes = request.Notes;
        person.Email = request.Email;
        person.Phone = request.Phone;
            person.ProfileImage = request.Photo ?? request.ProfileImage;
        person.IsAlive = !person.IsDeceased;
        person.Visibility = request.Visibility;
        person.HideDateOfBirth = request.HideDateOfBirth;
        person.HidePhone = request.HidePhone;
        person.HideEmail = request.HideEmail;
        person.HideAddress = request.HideAddress;
        person.HideDocuments = request.HideDocuments;
        person.HideProfile = request.HideProfile;
        person.UpdatedDate = DateTime.UtcNow;

        await _unitOfWork.Repository<Person>().UpdateAsync(person);
        await _unitOfWork.SaveChangesAsync();
        if (_familyCache != null)
        {
            await _familyCache.InvalidateFamilyAsync(previousFamilyId);
            if (previousFamilyId != person.FamilyId)
                await _familyCache.InvalidateFamilyAsync(person.FamilyId);
        }
        if (_realtimeService != null)
            await _realtimeService.PublishAsync(new FamilyRealtimeEvent(person.FamilyId, "PersonUpdated", person.Id, new { person.DisplayName }));

        return _mapper.Map<PersonDto>(person);
    }

    private async Task<bool> CanEditTargetFamilyAsync(Guid familyId, CancellationToken cancellationToken)
    {
        if (_currentUserService?.IsPlatformAdmin == true)
            return true;
        if (!Guid.TryParse(_currentUserService?.UserId, out var userId) || _familyAccessService == null)
            return false;

        var accessLevel = await _familyAccessService.GetAccessLevelAsync(familyId, userId, cancellationToken);
        return accessLevel.HasValue && accessLevel.Value <= FamilyAccessLevel.Editor;
    }

    private async Task EnsurePrimaryMembershipAsync(Person person, CancellationToken cancellationToken)
    {
        var memberships = await _unitOfWork.Repository<PersonFamilyMembership>().GetQueryable()
            .Where(membership => membership.PersonId == person.Id)
            .ToListAsync(cancellationToken);
        var primary = memberships.FirstOrDefault(membership => membership.FamilyId == person.FamilyId && membership.IsPrimary);
        primary ??= memberships.FirstOrDefault(membership => membership.FamilyId == person.FamilyId);
        if (primary == null)
        {
            primary = new PersonFamilyMembership
            {
                Id = Guid.NewGuid(),
                PersonId = person.Id,
                FamilyId = person.FamilyId,
                MembershipType = MembershipType.Lineage,
                CreatedDate = DateTime.UtcNow
            };
            await _unitOfWork.Repository<PersonFamilyMembership>().AddAsync(primary);
        }

        foreach (var membership in memberships)
            membership.IsPrimary = membership.Id == primary.Id;
        primary.IsPrimary = true;
    }
}

public class DeletePersonCommandHandler : IRequestHandler<DeletePersonCommand, bool>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IFamilyCacheService? _familyCache;
    private readonly ICurrentUserService? _currentUserService;
    private readonly IFamilyAccessService? _familyAccessService;

    public DeletePersonCommandHandler(
        IUnitOfWork unitOfWork,
        IFamilyCacheService? familyCache = null,
        ICurrentUserService? currentUserService = null,
        IFamilyAccessService? familyAccessService = null)
    {
        _unitOfWork = unitOfWork;
        _familyCache = familyCache;
        _currentUserService = currentUserService;
        _familyAccessService = familyAccessService;
    }

    public async Task<bool> Handle(DeletePersonCommand request, CancellationToken cancellationToken)
    {
        var person = await _unitOfWork.Repository<Person>().GetByIdAsync(request.Id);
        if (person == null)
            throw new KeyNotFoundException($"Person with ID {request.Id} not found");

        await EnsureCanManageAsync(person.FamilyId, cancellationToken);
        await PersonLifecycleDeletion.DeletePersonRecordsAsync(_unitOfWork, person, Guid.NewGuid(), cancellationToken);

        await _unitOfWork.Repository<Person>().UpdateAsync(person);
        await _unitOfWork.SaveChangesAsync();
        if (_familyCache != null)
            await _familyCache.InvalidateFamilyAsync(person.FamilyId, cancellationToken);

        return true;
    }

    private async Task EnsureCanManageAsync(Guid familyId, CancellationToken cancellationToken)
    {
        if (_currentUserService?.IsPlatformAdmin == true)
            return;
        if (!Guid.TryParse(_currentUserService?.UserId, out var userId) || _familyAccessService == null)
            throw new AccessDeniedException("Family administration access is required.");
        var accessLevel = await _familyAccessService.GetAccessLevelAsync(familyId, userId, cancellationToken);
        if (accessLevel is not (FamilyAccessLevel.FamilyOwner or FamilyAccessLevel.FamilyAdmin))
            throw new AccessDeniedException("Family administration access is required.");
    }
}

public class RestorePersonCommandHandler : IRequestHandler<RestorePersonCommand, bool>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IFamilyCacheService? _familyCache;
    private readonly ICurrentUserService? _currentUserService;
    private readonly IFamilyAccessService? _familyAccessService;

    public RestorePersonCommandHandler(
        IUnitOfWork unitOfWork,
        IFamilyCacheService? familyCache = null,
        ICurrentUserService? currentUserService = null,
        IFamilyAccessService? familyAccessService = null)
    {
        _unitOfWork = unitOfWork;
        _familyCache = familyCache;
        _currentUserService = currentUserService;
        _familyAccessService = familyAccessService;
    }

    public async Task<bool> Handle(RestorePersonCommand request, CancellationToken cancellationToken)
    {
        var person = await _unitOfWork.Repository<Person>().GetQueryable().IgnoreQueryFilters()
            .FirstOrDefaultAsync(item => item.Id == request.Id, cancellationToken);
        if (person == null)
            throw new KeyNotFoundException($"Person with ID {request.Id} not found.");
        if (!person.IsDeleted || !person.DeletionBatchId.HasValue)
            throw new InvalidOperationException("The person has no deletion batch to restore.");

        var family = await _unitOfWork.Repository<Family>().GetQueryable()
            .FirstOrDefaultAsync(item => item.Id == person.FamilyId, cancellationToken);
        if (family == null)
            throw new InvalidOperationException("Restore the person's family before restoring this person.");
        if (_currentUserService?.IsPlatformAdmin != true)
        {
            if (!Guid.TryParse(_currentUserService?.UserId, out var userId) || _familyAccessService == null)
                throw new AccessDeniedException("Family administration access is required.");
            var accessLevel = await _familyAccessService.GetAccessLevelAsync(person.FamilyId, userId, cancellationToken);
            if (accessLevel is not (FamilyAccessLevel.FamilyOwner or FamilyAccessLevel.FamilyAdmin))
                throw new AccessDeniedException("Family administration access is required.");
        }

        var batchId = person.DeletionBatchId.Value;
        await PersonLifecycleDeletion.RestoreBatchAsync(_unitOfWork, batchId, cancellationToken);
        await _unitOfWork.SaveChangesAsync();
        if (_familyCache != null)
            await _familyCache.InvalidateFamilyAsync(person.FamilyId, cancellationToken);

        return true;
    }
}

public class AddRelatedPersonCommandHandler : IRequestHandler<AddRelatedPersonCommand, PersonDto>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IFamilyRealtimeService? _realtimeService;

    public AddRelatedPersonCommandHandler(IUnitOfWork unitOfWork, IMapper mapper, IFamilyRealtimeService? realtimeService = null)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _realtimeService = realtimeService;
    }

    public async Task<PersonDto> Handle(AddRelatedPersonCommand request, CancellationToken cancellationToken)
    {
        var existingPerson = await _unitOfWork.Repository<Person>().GetByIdAsync(request.ExistingPersonId);
        if (existingPerson == null || existingPerson.FamilyId != request.FamilyId)
            throw new Exception("The selected person was not found in this family.");

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            var person = new Person
            {
                Id = Guid.NewGuid(),
                FamilyId = request.FamilyId,
                FirstName = request.FirstName,
                MiddleName = request.MiddleName,
                LastName = request.LastName,
                Gender = request.Gender,
                IsAlive = true,
                Visibility = PersonVisibility.FamilyOnly,
                CreatedDate = DateTime.UtcNow
            };
            await _unitOfWork.Repository<Person>().AddAsync(person);

            var normalized = RelationshipNormalizer.Normalize(
                person.Id,
                existingPerson.Id,
                request.RelationshipType);
            var relationship = new Relationship
            {
                Id = Guid.NewGuid(),
                PersonId = normalized.PersonId,
                RelatedPersonId = normalized.RelatedPersonId,
                RelationshipType = normalized.RelationshipType,
                Category = normalized.Category,
                Subtype = normalized.Subtype,
                CreatedDate = DateTime.UtcNow
            };
            await _unitOfWork.Repository<Relationship>().AddAsync(relationship);
            await _unitOfWork.SaveChangesAsync();
            await _unitOfWork.CommitAsync();
            if (_realtimeService != null)
            {
                await _realtimeService.PublishAsync(new FamilyRealtimeEvent(person.FamilyId, "PersonCreated", person.Id, new { person.DisplayName }));
                await _realtimeService.PublishAsync(new FamilyRealtimeEvent(person.FamilyId, "RelationshipCreated", relationship.Id, new { relationship.PersonId, relationship.RelatedPersonId, relationship.RelationshipType }));
            }
            return _mapper.Map<PersonDto>(person);
        }
        catch
        {
            await _unitOfWork.RollbackAsync();
            throw;
        }
    }
}

public class AddChildWithParentsCommandHandler : IRequestHandler<AddChildWithParentsCommand, PersonDto>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IFamilyRealtimeService? _realtimeService;

    public AddChildWithParentsCommandHandler(IUnitOfWork unitOfWork, IMapper mapper, IFamilyRealtimeService? realtimeService = null)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _realtimeService = realtimeService;
    }

    public async Task<PersonDto> Handle(AddChildWithParentsCommand request, CancellationToken cancellationToken)
    {
        if (request.FirstParentId == request.SecondParentId)
            throw new InvalidOperationException("Choose two different parents.");

        var parents = await _unitOfWork.Repository<Person>().GetQueryable()
            .Where(person => person.Id == request.FirstParentId || person.Id == request.SecondParentId)
            .ToListAsync(cancellationToken);
        if (parents.Count != 2 || parents.Any(parent => parent.FamilyId != request.FamilyId))
            throw new InvalidOperationException("Both parents must belong to the selected family.");

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            var child = new Person
            {
                Id = Guid.NewGuid(),
                FamilyId = request.FamilyId,
                FirstName = request.FirstName,
                MiddleName = request.MiddleName,
                LastName = request.LastName,
                Gender = request.Gender,
                DateOfBirth = request.BirthDate,
                IsAlive = true,
                Visibility = PersonVisibility.FamilyOnly,
                CreatedDate = DateTime.UtcNow
            };
            await _unitOfWork.Repository<Person>().AddAsync(child);

            await _unitOfWork.Repository<Relationship>().AddAsync(new Relationship
            {
                Id = Guid.NewGuid(),
                PersonId = request.FirstParentId,
                RelatedPersonId = child.Id,
                RelationshipType = RelationshipType.Parent,
                Category = RelationshipCategory.ParentChild,
                Subtype = RelationshipSubtype.Biological,
                CreatedDate = DateTime.UtcNow
            });
            await _unitOfWork.Repository<Relationship>().AddAsync(new Relationship
            {
                Id = Guid.NewGuid(),
                PersonId = request.SecondParentId,
                RelatedPersonId = child.Id,
                RelationshipType = RelationshipType.Parent,
                Category = RelationshipCategory.ParentChild,
                Subtype = RelationshipSubtype.Biological,
                CreatedDate = DateTime.UtcNow
            });
            await _unitOfWork.Repository<FamilyEvent>().AddAsync(new FamilyEvent
            {
                Id = Guid.NewGuid(),
                FamilyId = request.FamilyId,
                PersonId = child.Id,
                EventType = EventType.Birth,
                EventDate = request.BirthDate ?? DateTime.UtcNow,
                Title = $"Birth: {child.FirstName} {child.LastName}",
                CreatedDate = DateTime.UtcNow
            });

            await _unitOfWork.SaveChangesAsync();
            await _unitOfWork.CommitAsync();
            if (_realtimeService != null)
                await _realtimeService.PublishAsync(new FamilyRealtimeEvent(child.FamilyId, "PersonCreated", child.Id, new { child.DisplayName }));
            return _mapper.Map<PersonDto>(child);
        }
        catch
        {
            await _unitOfWork.RollbackAsync();
            throw;
        }
    }
}

// Relationship Command Handlers
public class CreateRelationshipCommandHandler : IRequestHandler<CreateRelationshipCommand, RelationshipDto>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IConfiguration? _configuration;
    private readonly IFamilyRealtimeService? _realtimeService;
    private readonly IFamilyCacheService? _familyCache;

    public CreateRelationshipCommandHandler(IUnitOfWork unitOfWork, IMapper mapper, IConfiguration? configuration = null, IFamilyRealtimeService? realtimeService = null, IFamilyCacheService? familyCache = null)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _configuration = configuration;
        _realtimeService = realtimeService;
        _familyCache = familyCache;
    }

    public async Task<RelationshipDto> Handle(CreateRelationshipCommand request, CancellationToken cancellationToken)
    {
        var fromPersonId = request.FromPersonId != Guid.Empty ? request.FromPersonId : request.PersonId;
        var toPersonId = request.ToPersonId != Guid.Empty ? request.ToPersonId : request.RelatedPersonId;
        var requestedType = request.RelationshipTypeId.HasValue
            ? (RelationshipType)request.RelationshipTypeId.Value
            : request.RelationshipType;
        var normalized = RelationshipNormalizer.Normalize(fromPersonId, toPersonId, requestedType);
        if (request.StartDate.HasValue && request.EndDate.HasValue && request.EndDate < request.StartDate)
            throw new InvalidOperationException("Relationship end date cannot precede its start date.");

        var people = await _unitOfWork.Repository<Person>().GetQueryable()
            .Where(person => person.Id == normalized.PersonId || person.Id == normalized.RelatedPersonId)
            .ToListAsync();
        if (people.Count != 2)
            throw new InvalidOperationException("Both people must exist before creating a relationship.");

        if (normalized.Category == RelationshipCategory.ParentChild)
        {
            var parent = people.Single(person => person.Id == normalized.PersonId);
            var child = people.Single(person => person.Id == normalized.RelatedPersonId);
            if (parent.DateOfBirth.HasValue && child.DateOfBirth.HasValue &&
                child.DateOfBirth.Value.Date <= parent.DateOfBirth.Value.Date)
                throw new InvalidOperationException("A child must be born after the parent's birth date.");

            var existingParents = await _unitOfWork.Repository<Relationship>().GetQueryable()
                .CountAsync(item => item.Category == RelationshipCategory.ParentChild &&
                                    item.Subtype == RelationshipSubtype.Biological &&
                                    item.RelatedPersonId == child.Id &&
                                    (!item.EndDate.HasValue || item.EndDate > DateTime.UtcNow));
            if (normalized.Subtype == RelationshipSubtype.Biological && existingParents >= 2)
                throw new InvalidOperationException("A person cannot have more than two biological parents.");

            var links = await _unitOfWork.Repository<Relationship>().GetQueryable()
                .Where(item => item.Category == RelationshipCategory.ParentChild &&
                               (!item.EndDate.HasValue || item.EndDate > DateTime.UtcNow))
                .Select(item => new { item.PersonId, item.RelatedPersonId })
                .ToListAsync();
            var childrenByParent = links.GroupBy(link => link.PersonId)
                .ToDictionary(group => group.Key, group => group.Select(link => link.RelatedPersonId).ToArray());
            var visited = new HashSet<Guid>();
            var frontier = new Queue<Guid>();
            frontier.Enqueue(child.Id);
            while (frontier.Count > 0)
            {
                var current = frontier.Dequeue();
                if (!visited.Add(current))
                    continue;
                if (current == parent.Id)
                    throw new InvalidOperationException("This parent-child link would create a family-tree cycle.");
                if (childrenByParent.TryGetValue(current, out var descendants))
                    foreach (var descendant in descendants)
                        frontier.Enqueue(descendant);
            }
        }

        var duplicate = await _unitOfWork.Repository<Relationship>().GetQueryable()
            .AnyAsync(item => item.PersonId == normalized.PersonId &&
                              item.RelatedPersonId == normalized.RelatedPersonId &&
                              item.Category == normalized.Category &&
                              item.Subtype == normalized.Subtype);
        if (duplicate)
            throw new InvalidOperationException("This relationship already exists.");

        var relationship = new Relationship
        {
            Id = Guid.NewGuid(),
            PersonId = normalized.PersonId,
            RelatedPersonId = normalized.RelatedPersonId,
            RelationshipType = normalized.RelationshipType,
            Category = normalized.Category,
            Subtype = normalized.Subtype,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            Notes = request.Notes,
            CreatedDate = DateTime.UtcNow
        };

        await _unitOfWork.Repository<Relationship>().AddAsync(relationship);
        await _unitOfWork.SaveChangesAsync();
        if (_familyCache != null) await _familyCache.InvalidateFamilyAsync(people[0].FamilyId);
        var familyId = people[0].FamilyId;
        if (_realtimeService != null)
            await _realtimeService.PublishAsync(new FamilyRealtimeEvent(familyId, "RelationshipCreated", relationship.Id, new { relationship.PersonId, relationship.RelatedPersonId, relationship.RelationshipType, RelatedPersonName = people.Single(person => person.Id == relationship.RelatedPersonId).DisplayName }));

        return _mapper.Map<RelationshipDto>(relationship);
    }

}

public class UpdateRelationshipCommandHandler : IRequestHandler<UpdateRelationshipCommand, RelationshipDto>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IFamilyCacheService? _familyCache;

    public UpdateRelationshipCommandHandler(IUnitOfWork unitOfWork, IMapper mapper, IFamilyCacheService? familyCache = null)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _familyCache = familyCache;
    }

    public async Task<RelationshipDto> Handle(UpdateRelationshipCommand request, CancellationToken cancellationToken)
    {
        var relationship = await _unitOfWork.Repository<Relationship>().GetByIdAsync(request.Id);
        if (relationship == null)
            throw new Exception($"Relationship with ID {request.Id} not found");

        relationship.RelationshipType = request.RelationshipTypeId.HasValue
            ? (RelationshipType)request.RelationshipTypeId.Value
            : request.RelationshipType;
        var normalized = RelationshipNormalizer.Normalize(
            relationship.PersonId,
            relationship.RelatedPersonId,
            relationship.RelationshipType);
        relationship.PersonId = normalized.PersonId;
        relationship.RelatedPersonId = normalized.RelatedPersonId;
        relationship.RelationshipType = normalized.RelationshipType;
        relationship.Category = normalized.Category;
        relationship.Subtype = normalized.Subtype;
        relationship.StartDate = request.StartDate;
        relationship.EndDate = request.EndDate;
        relationship.Notes = request.Notes;
        relationship.UpdatedDate = DateTime.UtcNow;

        await _unitOfWork.Repository<Relationship>().UpdateAsync(relationship);
        await _unitOfWork.SaveChangesAsync();
        if (_familyCache != null)
        {
            var person = await _unitOfWork.Repository<Person>().GetByIdAsync(relationship.PersonId);
            if (person != null)
                await _familyCache.InvalidateFamilyAsync(person.FamilyId, cancellationToken);
        }

        return _mapper.Map<RelationshipDto>(relationship);
    }
}

public class DeleteRelationshipCommandHandler : IRequestHandler<DeleteRelationshipCommand, bool>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IFamilyRealtimeService? _realtimeService;
    private readonly IFamilyCacheService? _familyCache;

    public DeleteRelationshipCommandHandler(IUnitOfWork unitOfWork, IFamilyRealtimeService? realtimeService = null, IFamilyCacheService? familyCache = null)
    {
        _unitOfWork = unitOfWork;
        _realtimeService = realtimeService;
        _familyCache = familyCache;
    }

    public async Task<bool> Handle(DeleteRelationshipCommand request, CancellationToken cancellationToken)
    {
        var relationship = await _unitOfWork.Repository<Relationship>().GetByIdAsync(request.Id);
        if (relationship == null)
            throw new Exception($"Relationship with ID {request.Id} not found");

        relationship.IsDeleted = true;
        relationship.UpdatedDate = DateTime.UtcNow;

        await _unitOfWork.Repository<Relationship>().UpdateAsync(relationship);
        await _unitOfWork.SaveChangesAsync();
        var person = await _unitOfWork.Repository<Person>().GetByIdAsync(relationship.PersonId);
        if (_familyCache != null && person != null) await _familyCache.InvalidateFamilyAsync(person.FamilyId);
        if (_realtimeService != null && person != null)
            await _realtimeService.PublishAsync(new FamilyRealtimeEvent(person.FamilyId, "RelationshipDeleted", relationship.Id, new { relationship.PersonId, relationship.RelatedPersonId, relationship.RelationshipType }));

        return true;
    }
}

// Address Command Handlers
public class CreateAddressCommandHandler : IRequestHandler<CreateAddressCommand, AddressDto>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public CreateAddressCommandHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<AddressDto> Handle(CreateAddressCommand request, CancellationToken cancellationToken)
    {
        var address = new Address
        {
            Id = Guid.NewGuid(),
            PersonId = request.PersonId,
            AddressLine1 = request.AddressLine1,
            AddressLine2 = request.AddressLine2,
            City = request.City,
            State = request.State,
            Country = request.Country,
            PostalCode = request.PostalCode,
            CreatedDate = DateTime.UtcNow
        };

        await _unitOfWork.Repository<Address>().AddAsync(address);
        await _unitOfWork.SaveChangesAsync();

        return _mapper.Map<AddressDto>(address);
    }
}

public class UpdateAddressCommandHandler : IRequestHandler<UpdateAddressCommand, AddressDto>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public UpdateAddressCommandHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<AddressDto> Handle(UpdateAddressCommand request, CancellationToken cancellationToken)
    {
        var address = await _unitOfWork.Repository<Address>().GetByIdAsync(request.Id);
        if (address == null)
            throw new Exception($"Address with ID {request.Id} not found");

        address.AddressLine1 = request.AddressLine1;
        address.AddressLine2 = request.AddressLine2;
        address.City = request.City;
        address.State = request.State;
        address.Country = request.Country;
        address.PostalCode = request.PostalCode;
        address.UpdatedDate = DateTime.UtcNow;

        await _unitOfWork.Repository<Address>().UpdateAsync(address);
        await _unitOfWork.SaveChangesAsync();

        return _mapper.Map<AddressDto>(address);
    }
}

public class DeleteAddressCommandHandler : IRequestHandler<DeleteAddressCommand, bool>
{
    private readonly IUnitOfWork _unitOfWork;

    public DeleteAddressCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<bool> Handle(DeleteAddressCommand request, CancellationToken cancellationToken)
    {
        var address = await _unitOfWork.Repository<Address>().GetByIdAsync(request.Id);
        if (address == null)
            throw new Exception($"Address with ID {request.Id} not found");

        address.IsDeleted = true;
        address.UpdatedDate = DateTime.UtcNow;

        await _unitOfWork.Repository<Address>().UpdateAsync(address);
        await _unitOfWork.SaveChangesAsync();

        return true;
    }
}

// Document Command Handlers
public class CreateDocumentCommandHandler : IRequestHandler<CreateDocumentCommand, DocumentDto>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public CreateDocumentCommandHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<DocumentDto> Handle(CreateDocumentCommand request, CancellationToken cancellationToken)
    {
        var personExists = await _unitOfWork.Repository<Person>().GetQueryable()
            .AnyAsync(x => x.Id == request.PersonId, cancellationToken);

        if (!personExists)
        {
            throw new InvalidOperationException("Person was not found.");
        }

        var document = new Document
        {
            Id = Guid.NewGuid(),
            PersonId = request.PersonId,
            DocumentName = request.DocumentName,
            DocumentType = request.DocumentType,
            FilePath = request.FilePath,
            Description = request.Description,
            Category = request.Category,
            AccessLevel = request.AccessLevel,
            DocumentGroupId = Guid.NewGuid(),
            VersionNumber = 1,
            IsCurrent = true,
            UploadedDate = DateTime.UtcNow
        };

        await _unitOfWork.Repository<Document>().AddAsync(document);
        await _unitOfWork.SaveChangesAsync();

        return _mapper.Map<DocumentDto>(document);
    }
}

public class UpdateDocumentCommandHandler : IRequestHandler<UpdateDocumentCommand, DocumentDto>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public UpdateDocumentCommandHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<DocumentDto> Handle(UpdateDocumentCommand request, CancellationToken cancellationToken)
    {
        var document = await _unitOfWork.Repository<Document>().GetByIdAsync(request.Id);
        if (document == null)
        {
            throw new InvalidOperationException("Document was not found.");
        }

        document.DocumentName = request.DocumentName;
        document.DocumentType = request.DocumentType;
        document.Description = request.Description;
        document.Category = request.Category;
        document.AccessLevel = request.AccessLevel;
        document.UpdatedDate = DateTime.UtcNow;

        await _unitOfWork.Repository<Document>().UpdateAsync(document);
        await _unitOfWork.SaveChangesAsync();

        return _mapper.Map<DocumentDto>(document);
    }
}

public class DeleteDocumentCommandHandler : IRequestHandler<DeleteDocumentCommand, bool>
{
    private readonly IUnitOfWork _unitOfWork;

    public DeleteDocumentCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<bool> Handle(DeleteDocumentCommand request, CancellationToken cancellationToken)
    {
        var document = await _unitOfWork.Repository<Document>().GetByIdAsync(request.Id);
        if (document == null)
        {
            throw new InvalidOperationException("Document was not found.");
        }

        document.IsDeleted = true;
        document.UpdatedDate = DateTime.UtcNow;

        await _unitOfWork.Repository<Document>().UpdateAsync(document);
        await _unitOfWork.SaveChangesAsync();

        return true;
    }
}

public class UploadPersonDocumentCommandHandler : IRequestHandler<UploadPersonDocumentCommand, DocumentDto>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IBlobStorageService _blobStorageService;
    private readonly IFileScanner _fileScanner;

    public UploadPersonDocumentCommandHandler(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        IBlobStorageService blobStorageService,
        IFileScanner fileScanner)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _blobStorageService = blobStorageService;
        _fileScanner = fileScanner;
    }

    public async Task<DocumentDto> Handle(UploadPersonDocumentCommand request, CancellationToken cancellationToken)
    {
        var personExists = await _unitOfWork.Repository<Person>().GetQueryable()
            .AnyAsync(x => x.Id == request.PersonId, cancellationToken);

        if (!personExists)
        {
            throw new InvalidOperationException("Person was not found.");
        }

        await using var stream = new MemoryStream(request.Content, writable: false);
        var scan = await _fileScanner.ScanAsync(stream, cancellationToken);
        if (!scan.IsClean)
            throw new InvalidOperationException($"The uploaded document was rejected by malware scanning: {scan.ThreatName ?? "malware detected"}.");

        stream.Position = 0;
        var fileUrl = await _blobStorageService.UploadAsync(stream, request.FileName, request.ContentType, cancellationToken);

        var documentGroupId = Guid.NewGuid();
        var versionNumber = 1;
        if (request.VersionOfDocumentId.HasValue)
        {
            var previousVersion = await _unitOfWork.Repository<Document>().GetByIdAsync(request.VersionOfDocumentId.Value);
            if (previousVersion == null || previousVersion.PersonId != request.PersonId)
                throw new InvalidOperationException("The document version source was not found for this person.");

            documentGroupId = previousVersion.DocumentGroupId == Guid.Empty
                ? previousVersion.Id
                : previousVersion.DocumentGroupId;
            versionNumber = await _unitOfWork.Repository<Document>().GetQueryable()
                .Where(document => document.DocumentGroupId == documentGroupId && !document.IsDeleted)
                .Select(document => (int?)document.VersionNumber)
                .MaxAsync(cancellationToken) ?? previousVersion.VersionNumber;
            previousVersion.IsCurrent = false;
            await _unitOfWork.Repository<Document>().UpdateAsync(previousVersion);
        }

        var document = new Document
        {
            Id = Guid.NewGuid(),
            PersonId = request.PersonId,
            DocumentName = request.FileName,
            DocumentType = request.ContentType,
            FilePath = fileUrl,
            ContentType = request.ContentType,
            FileSizeBytes = request.Content.LongLength,
            Description = request.Description,
            Category = request.Category,
            DocumentGroupId = documentGroupId,
            VersionNumber = versionNumber + (request.VersionOfDocumentId.HasValue ? 1 : 0),
            IsCurrent = true,
            AccessLevel = request.AccessLevel,
            UploadedDate = DateTime.UtcNow
        };

        await _unitOfWork.Repository<Document>().AddAsync(document);
        await _unitOfWork.SaveChangesAsync();

        return _mapper.Map<DocumentDto>(document);
    }
}

// Family Event Command Handlers
public class CreateFamilyEventCommandHandler : IRequestHandler<CreateFamilyEventCommand, FamilyEventDto>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public CreateFamilyEventCommandHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<FamilyEventDto> Handle(CreateFamilyEventCommand request, CancellationToken cancellationToken)
    {
        var familyExists = await _unitOfWork.Repository<Family>().GetByIdAsync(request.FamilyId);
        if (familyExists == null)
            throw new InvalidOperationException($"Family with ID {request.FamilyId} not found");

        if (request.PersonId.HasValue)
        {
            var person = await _unitOfWork.Repository<Person>().GetByIdAsync(request.PersonId.Value);
            if (person == null || person.FamilyId != request.FamilyId)
                throw new InvalidOperationException("The event person must belong to the selected family");
        }

        if (request.LocationId.HasValue)
        {
            var location = await _unitOfWork.Repository<Location>().GetByIdAsync(request.LocationId.Value);
            if (location == null || location.FamilyId != request.FamilyId)
                throw new InvalidOperationException("The event location must belong to the selected family.");
        }

        var familyEvent = new FamilyEvent
        {
            Id = Guid.NewGuid(),
            FamilyId = request.FamilyId,
            PersonId = request.PersonId,
            LocationId = request.LocationId,
            EventType = request.EventType,
            EventDate = request.EventDate,
            Location = request.Location,
            Title = request.Title,
            Description = request.Description,
            CreatedBy = request.CreatedBy,
            CreatedDate = DateTime.UtcNow
        };

        await _unitOfWork.Repository<FamilyEvent>().AddAsync(familyEvent);
        await _unitOfWork.SaveChangesAsync();

        return _mapper.Map<FamilyEventDto>(familyEvent);
    }
}

public class UpdateFamilyEventCommandHandler : IRequestHandler<UpdateFamilyEventCommand, FamilyEventDto>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public UpdateFamilyEventCommandHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<FamilyEventDto> Handle(UpdateFamilyEventCommand request, CancellationToken cancellationToken)
    {
        var familyEvent = await _unitOfWork.Repository<FamilyEvent>().GetByIdAsync(request.Id);
        if (familyEvent == null)
            throw new InvalidOperationException($"Family Event with ID {request.Id} not found");

        if (request.LocationId.HasValue)
        {
            var location = await _unitOfWork.Repository<Location>().GetByIdAsync(request.LocationId.Value);
            if (location == null || location.FamilyId != familyEvent.FamilyId)
                throw new InvalidOperationException("The event location must belong to the event's family.");
        }

        if (request.PersonId.HasValue)
        {
            var person = await _unitOfWork.Repository<Person>().GetByIdAsync(request.PersonId.Value);
            if (person == null || person.FamilyId != familyEvent.FamilyId)
                throw new InvalidOperationException("The event person must belong to the event family");
        }

        if (request.LocationId.HasValue && await _unitOfWork.Repository<Location>().GetByIdAsync(request.LocationId.Value) == null)
            throw new InvalidOperationException("The selected event location was not found");

        familyEvent.PersonId = request.PersonId;
        familyEvent.LocationId = request.LocationId;
        familyEvent.EventType = request.EventType;
        familyEvent.EventDate = request.EventDate;
        familyEvent.Location = request.Location;
        familyEvent.Title = request.Title;
        familyEvent.Description = request.Description;
        familyEvent.UpdatedDate = DateTime.UtcNow;

        await _unitOfWork.Repository<FamilyEvent>().UpdateAsync(familyEvent);
        await _unitOfWork.SaveChangesAsync();

        return _mapper.Map<FamilyEventDto>(familyEvent);
    }
}

public class DeleteFamilyEventCommandHandler : IRequestHandler<DeleteFamilyEventCommand, bool>
{
    private readonly IUnitOfWork _unitOfWork;

    public DeleteFamilyEventCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<bool> Handle(DeleteFamilyEventCommand request, CancellationToken cancellationToken)
    {
        var familyEvent = await _unitOfWork.Repository<FamilyEvent>().GetByIdAsync(request.Id);
        if (familyEvent == null)
            throw new InvalidOperationException($"Family Event with ID {request.Id} not found");

        familyEvent.IsDeleted = true;
        familyEvent.UpdatedDate = DateTime.UtcNow;

        await _unitOfWork.Repository<FamilyEvent>().UpdateAsync(familyEvent);
        await _unitOfWork.SaveChangesAsync();

        return true;
    }
}
