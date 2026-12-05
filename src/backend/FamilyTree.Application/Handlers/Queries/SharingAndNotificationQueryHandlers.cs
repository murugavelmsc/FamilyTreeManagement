using AutoMapper;
using FamilyTree.Application.Authorization;
using FamilyTree.Application.DTOs;
using FamilyTree.Application.Interfaces;
using FamilyTree.Application.Queries;
using FamilyTree.Domain.Entities;
using FamilyTree.Domain.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FamilyTree.Application.Handlers.Queries;

// Notification Query Handlers
public class GetNotificationsByUserQueryHandler : IRequestHandler<GetNotificationsByUserQuery, IEnumerable<NotificationDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ICurrentUserService? _currentUserService;

    public GetNotificationsByUserQueryHandler(IUnitOfWork unitOfWork, IMapper mapper, ICurrentUserService? currentUserService = null)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _currentUserService = currentUserService;
    }

    public async Task<IEnumerable<NotificationDto>> Handle(GetNotificationsByUserQuery request, CancellationToken cancellationToken)
    {
        NotificationAuthorization.EnsureOwner(_currentUserService, request.UserId);
        var query = _unitOfWork.Repository<Notification>().GetQueryable()
            .Where(n => n.UserId == request.UserId && !n.IsDeleted)
            .OrderByDescending(n => n.NotificationDate);

        var pageNumber = request.PageNumber <= 0 ? 1 : request.PageNumber;
        var pageSize = request.PageSize <= 0 ? 20 : Math.Min(request.PageSize, 100);

        var notifications = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return _mapper.Map<IEnumerable<NotificationDto>>(notifications);
    }
}

public class GetUnreadNotificationsQueryHandler : IRequestHandler<GetUnreadNotificationsQuery, IEnumerable<NotificationDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ICurrentUserService? _currentUserService;

    public GetUnreadNotificationsQueryHandler(IUnitOfWork unitOfWork, IMapper mapper, ICurrentUserService? currentUserService = null)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _currentUserService = currentUserService;
    }

    public async Task<IEnumerable<NotificationDto>> Handle(GetUnreadNotificationsQuery request, CancellationToken cancellationToken)
    {
        NotificationAuthorization.EnsureOwner(_currentUserService, request.UserId);
        var notifications = await _unitOfWork.Repository<Notification>()
            .FindAsync(n => n.UserId == request.UserId && !n.IsRead && !n.IsDeleted, cancellationToken);
        return _mapper.Map<IEnumerable<NotificationDto>>(notifications.OrderByDescending(n => n.NotificationDate));
    }
}

public class GetNotificationByIdQueryHandler : IRequestHandler<GetNotificationByIdQuery, NotificationDto?>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ICurrentUserService? _currentUserService;

    public GetNotificationByIdQueryHandler(IUnitOfWork unitOfWork, IMapper mapper, ICurrentUserService? currentUserService = null)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _currentUserService = currentUserService;
    }

    public async Task<NotificationDto?> Handle(GetNotificationByIdQuery request, CancellationToken cancellationToken)
    {
        var notification = await _unitOfWork.Repository<Notification>().GetByIdAsync(request.Id);
        if (notification != null)
            NotificationAuthorization.EnsureOwner(_currentUserService, notification.UserId);
        return notification == null ? null : _mapper.Map<NotificationDto>(notification);
    }
}

// AuditLog Query Handlers
public class GetAuditLogsByUserQueryHandler : IRequestHandler<GetAuditLogsByUserQuery, IEnumerable<AuditLogDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetAuditLogsByUserQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<IEnumerable<AuditLogDto>> Handle(GetAuditLogsByUserQuery request, CancellationToken cancellationToken)
    {
        var query = _unitOfWork.Repository<AuditLog>().GetQueryable()
            .Where(a => a.UserId == request.UserId && !a.IsDeleted)
            .OrderByDescending(a => a.ChangeDate);

        var pageNumber = request.PageNumber <= 0 ? 1 : request.PageNumber;
        var pageSize = request.PageSize <= 0 ? 50 : Math.Min(request.PageSize, 200);

        var logs = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Include(a => a.User)
            .ToListAsync(cancellationToken);

        return _mapper.Map<IEnumerable<AuditLogDto>>(logs);
    }
}

public class GetAuditLogsByEntityQueryHandler : IRequestHandler<GetAuditLogsByEntityQuery, IEnumerable<AuditLogDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetAuditLogsByEntityQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<IEnumerable<AuditLogDto>> Handle(GetAuditLogsByEntityQuery request, CancellationToken cancellationToken)
    {
        var logs = await _unitOfWork.Repository<AuditLog>()
            .FindAsync(a => a.EntityName == request.EntityName && a.EntityId == request.EntityId && !a.IsDeleted, cancellationToken);
        return _mapper.Map<IEnumerable<AuditLogDto>>(logs.OrderByDescending(a => a.ChangeDate));
    }
}

public class GetAuditLogsByActionQueryHandler : IRequestHandler<GetAuditLogsByActionQuery, IEnumerable<AuditLogDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetAuditLogsByActionQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<IEnumerable<AuditLogDto>> Handle(GetAuditLogsByActionQuery request, CancellationToken cancellationToken)
    {
        var query = _unitOfWork.Repository<AuditLog>().GetQueryable()
            .Where(a => !a.IsDeleted);

        if (request.Action.HasValue)
            query = query.Where(a => a.Action == request.Action.Value);

        if (request.FromDate.HasValue)
            query = query.Where(a => a.ChangeDate >= request.FromDate);

        if (request.ToDate.HasValue)
            query = query.Where(a => a.ChangeDate <= request.ToDate);

        query = query.OrderByDescending(a => a.ChangeDate);

        var pageNumber = request.PageNumber <= 0 ? 1 : request.PageNumber;
        var pageSize = request.PageSize <= 0 ? 50 : Math.Min(request.PageSize, 200);

        var logs = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Include(a => a.User)
            .ToListAsync(cancellationToken);

        return _mapper.Map<IEnumerable<AuditLogDto>>(logs);
    }
}

// FamilySharing Query Handlers
public class GetFamilySharingByIdQueryHandler : IRequestHandler<GetFamilySharingByIdQuery, FamilySharingDto?>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetFamilySharingByIdQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<FamilySharingDto?> Handle(GetFamilySharingByIdQuery request, CancellationToken cancellationToken)
    {
        var sharing = await _unitOfWork.Repository<FamilySharing>().GetByIdAsync(request.Id);
        return sharing == null ? null : _mapper.Map<FamilySharingDto>(sharing);
    }
}

public class GetFamilySharingsByFamilyQueryHandler : IRequestHandler<GetFamilySharingsByFamilyQuery, IEnumerable<FamilySharingDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetFamilySharingsByFamilyQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<IEnumerable<FamilySharingDto>> Handle(GetFamilySharingsByFamilyQuery request, CancellationToken cancellationToken)
    {
        var sharings = await _unitOfWork.Repository<FamilySharing>()
            .FindAsync(fs => fs.FamilyId == request.FamilyId &&
                             !fs.IsDeleted &&
                             (!fs.ExpiryDate.HasValue || fs.ExpiryDate > DateTime.UtcNow), cancellationToken);
        return _mapper.Map<IEnumerable<FamilySharingDto>>(sharings);
    }
}

public class GetFamiliesSharededWithUserQueryHandler : IRequestHandler<GetFamiliesSharededWithUserQuery, IEnumerable<FamilySharingDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public GetFamiliesSharededWithUserQueryHandler(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<IEnumerable<FamilySharingDto>> Handle(GetFamiliesSharededWithUserQuery request, CancellationToken cancellationToken)
    {
        var sharings = await _unitOfWork.Repository<FamilySharing>()
            .FindAsync(fs => fs.SharedWithUserId == request.UserId &&
                             !fs.IsDeleted &&
                             (!fs.ExpiryDate.HasValue || fs.ExpiryDate > DateTime.UtcNow), cancellationToken);
        return _mapper.Map<IEnumerable<FamilySharingDto>>(sharings);
    }
}

public class CheckFamilyAccessQueryHandler : IRequestHandler<CheckFamilyAccessQuery, FamilyTree.Domain.Enums.FamilyAccessLevel?>
{
    private readonly IUnitOfWork _unitOfWork;

    public CheckFamilyAccessQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<FamilyTree.Domain.Enums.FamilyAccessLevel?> Handle(CheckFamilyAccessQuery request, CancellationToken cancellationToken)
    {
        var family = await _unitOfWork.Repository<Family>().GetByIdAsync(request.FamilyId);
        if (family == null)
            return null;

        if (family.OwnerId == request.UserId)
            return FamilyTree.Domain.Enums.FamilyAccessLevel.Owner;

        var sharing = (await _unitOfWork.Repository<FamilySharing>()
            .FindAsync(fs => fs.FamilyId == request.FamilyId &&
                             fs.SharedWithUserId == request.UserId &&
                             !fs.IsDeleted &&
                             (!fs.ExpiryDate.HasValue || fs.ExpiryDate > DateTime.UtcNow), cancellationToken))
            .FirstOrDefault();

        return sharing?.AccessLevel ?? (!family.IsPrivate ? FamilyTree.Domain.Enums.FamilyAccessLevel.Viewer : null);
    }
}
