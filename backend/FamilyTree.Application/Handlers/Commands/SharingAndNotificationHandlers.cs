using AutoMapper;
using FamilyTree.Application.Authorization;
using FamilyTree.Application.Commands;
using FamilyTree.Application.DTOs;
using FamilyTree.Application.Interfaces;
using FamilyTree.Domain.Entities;
using FamilyTree.Domain.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FamilyTree.Application.Handlers.Commands;

// Notification Command Handlers
public class MarkNotificationAsReadCommandHandler : IRequestHandler<MarkNotificationAsReadCommand, bool>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService? _currentUserService;

    public MarkNotificationAsReadCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService? currentUserService = null)
    {
        _unitOfWork = unitOfWork;
        _currentUserService = currentUserService;
    }

    public async Task<bool> Handle(MarkNotificationAsReadCommand request, CancellationToken cancellationToken)
    {
        var notification = await _unitOfWork.Repository<Notification>().GetByIdAsync(request.NotificationId);
        if (notification == null)
            throw new KeyNotFoundException("Notification not found.");
        NotificationAuthorization.EnsureOwner(_currentUserService, notification.UserId);

        notification.IsRead = true;
        notification.UpdatedDate = DateTime.UtcNow;

        await _unitOfWork.Repository<Notification>().UpdateAsync(notification);
        await _unitOfWork.SaveChangesAsync();

        return true;
    }

}

public class DeleteNotificationCommandHandler : IRequestHandler<DeleteNotificationCommand, bool>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService? _currentUserService;

    public DeleteNotificationCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService? currentUserService = null)
    {
        _unitOfWork = unitOfWork;
        _currentUserService = currentUserService;
    }

    public async Task<bool> Handle(DeleteNotificationCommand request, CancellationToken cancellationToken)
    {
        var notification = await _unitOfWork.Repository<Notification>().GetByIdAsync(request.NotificationId);
        if (notification == null)
            throw new KeyNotFoundException("Notification not found.");
        NotificationAuthorization.EnsureOwner(_currentUserService, notification.UserId);

        notification.IsDeleted = true;
        notification.UpdatedDate = DateTime.UtcNow;

        await _unitOfWork.Repository<Notification>().UpdateAsync(notification);
        await _unitOfWork.SaveChangesAsync();

        return true;
    }

}

// FamilySharing Command Handlers
public class ShareFamilyCommandHandler : IRequestHandler<ShareFamilyCommand, FamilySharingDto>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IFamilyRealtimeService? _realtimeService;
    private readonly IFamilyCacheService? _familyCache;

    public ShareFamilyCommandHandler(IUnitOfWork unitOfWork, IMapper mapper, IFamilyRealtimeService? realtimeService = null, IFamilyCacheService? familyCache = null)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _realtimeService = realtimeService;
        _familyCache = familyCache;
    }

    public async Task<FamilySharingDto> Handle(ShareFamilyCommand request, CancellationToken cancellationToken)
    {
        if (request.ExpiryDate.HasValue && request.ExpiryDate.Value <= DateTime.UtcNow)
            throw new InvalidOperationException("Family access expiry must be in the future.");
        if (await _unitOfWork.Repository<Family>().GetByIdAsync(request.FamilyId) == null)
            throw new InvalidOperationException("The selected family was not found.");
        if (await _unitOfWork.Repository<User>().GetByIdAsync(request.SharedWithUserId) == null)
            throw new InvalidOperationException("The invited user was not found.");

        var existingSharing = await _unitOfWork.Repository<FamilySharing>().GetQueryable()
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(
                sharing => sharing.FamilyId == request.FamilyId &&
                           sharing.SharedWithUserId == request.SharedWithUserId,
                cancellationToken);
        var wasAlreadyActive = existingSharing != null && !existingSharing.IsDeleted;

        if (existingSharing != null)
        {
            existingSharing.IsDeleted = false;
            existingSharing.AccessLevel = request.AccessLevel;
            existingSharing.ExpiryDate = request.ExpiryDate;
            existingSharing.Notes = request.Notes;
            existingSharing.SharedDate = DateTime.UtcNow;
            existingSharing.UpdatedDate = DateTime.UtcNow;
            await _unitOfWork.Repository<FamilySharing>().UpdateAsync(existingSharing);
        }
        else
        {
            // Create new sharing
            var sharing = new FamilySharing
            {
                Id = Guid.NewGuid(),
                FamilyId = request.FamilyId,
                SharedWithUserId = request.SharedWithUserId,
                AccessLevel = request.AccessLevel,
                SharedDate = DateTime.UtcNow,
                ExpiryDate = request.ExpiryDate,
                Notes = request.Notes,
                CreatedDate = DateTime.UtcNow
            };

            await _unitOfWork.Repository<FamilySharing>().AddAsync(sharing);
        }

        await _unitOfWork.SaveChangesAsync();
        if (_familyCache != null)
            await _familyCache.InvalidateFamilyAsync(request.FamilyId, cancellationToken);
        if (!wasAlreadyActive && _realtimeService != null)
            await _realtimeService.PublishAsync(new FamilyRealtimeEvent(request.FamilyId, "FamilyMemberInvited", request.SharedWithUserId, new { request.AccessLevel }));

        var updatedSharing = existingSharing ?? (await _unitOfWork.Repository<FamilySharing>()
            .FindAsync(f => f.FamilyId == request.FamilyId && f.SharedWithUserId == request.SharedWithUserId, cancellationToken))
            .FirstOrDefault();

        return _mapper.Map<FamilySharingDto>(updatedSharing);
    }
}

public class UpdateFamilySharingCommandHandler : IRequestHandler<UpdateFamilySharingCommand, FamilySharingDto>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly IFamilyCacheService? _familyCache;

    public UpdateFamilySharingCommandHandler(IUnitOfWork unitOfWork, IMapper mapper, IFamilyCacheService? familyCache = null)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _familyCache = familyCache;
    }

    public async Task<FamilySharingDto> Handle(UpdateFamilySharingCommand request, CancellationToken cancellationToken)
    {
        if (request.ExpiryDate.HasValue && request.ExpiryDate.Value <= DateTime.UtcNow)
            throw new InvalidOperationException("Family access expiry must be in the future.");

        var sharing = await _unitOfWork.Repository<FamilySharing>().GetByIdAsync(request.Id);
        if (sharing == null)
            throw new Exception($"FamilySharing with ID {request.Id} not found");

        sharing.AccessLevel = request.AccessLevel;
        sharing.ExpiryDate = request.ExpiryDate;
        sharing.Notes = request.Notes;
        sharing.UpdatedDate = DateTime.UtcNow;

        await _unitOfWork.Repository<FamilySharing>().UpdateAsync(sharing);
        await _unitOfWork.SaveChangesAsync();
        if (_familyCache != null)
            await _familyCache.InvalidateFamilyAsync(sharing.FamilyId, cancellationToken);

        return _mapper.Map<FamilySharingDto>(sharing);
    }
}

public class RemoveFamilySharingCommandHandler : IRequestHandler<RemoveFamilySharingCommand, bool>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IFamilyCacheService? _familyCache;

    public RemoveFamilySharingCommandHandler(IUnitOfWork unitOfWork, IFamilyCacheService? familyCache = null)
    {
        _unitOfWork = unitOfWork;
        _familyCache = familyCache;
    }

    public async Task<bool> Handle(RemoveFamilySharingCommand request, CancellationToken cancellationToken)
    {
        var sharing = await _unitOfWork.Repository<FamilySharing>().GetByIdAsync(request.Id);
        if (sharing == null)
            throw new Exception($"FamilySharing with ID {request.Id} not found");

        sharing.IsDeleted = true;
        sharing.UpdatedDate = DateTime.UtcNow;

        await _unitOfWork.Repository<FamilySharing>().UpdateAsync(sharing);
        await _unitOfWork.SaveChangesAsync();
        if (_familyCache != null)
            await _familyCache.InvalidateFamilyAsync(sharing.FamilyId, cancellationToken);

        return true;
    }
}
