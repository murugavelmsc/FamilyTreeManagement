using FamilyTree.Application.DTOs;
using MediatR;

namespace FamilyTree.Application.Queries;

// Family Queries
public class GetFamilyByIdQuery : IRequest<FamilyDto?>
{
    public Guid Id { get; set; }
}

public class GetAllFamiliesQuery : IRequest<IEnumerable<FamilyDto>>
{
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? SortBy { get; set; }
    public bool Descending { get; set; }
    public string? Search { get; set; }
}

public class SearchFamiliesQuery : IRequest<IEnumerable<FamilyDto>>
{
    public string SearchTerm { get; set; } = string.Empty;
}

// Person Queries
public class GetPersonByIdQuery : IRequest<PersonDto?>
{
    public Guid Id { get; set; }
}

public class GetAllPersonsQuery : IRequest<IEnumerable<PersonDto>>
{
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? SortBy { get; set; }
    public bool Descending { get; set; }
    public Guid? FamilyId { get; set; }
    public string? Search { get; set; }
}

public class GetPersonsByFamilyQuery : IRequest<IEnumerable<PersonDto>>
{
    public Guid FamilyId { get; set; }
}

public class SearchPersonsByNameQuery : IRequest<IEnumerable<PersonDto>>
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
}

public class GlobalFamilySearchQuery : IRequest<IEnumerable<GlobalSearchResultDto>>
{
    public string SearchTerm { get; set; } = string.Empty;
    public Guid? FamilyId { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public FamilyTree.Domain.Enums.RelationshipType? RelationshipType { get; set; }
    public int? Generation { get; set; }
}

// Relationship Queries
public class GetRelationshipByIdQuery : IRequest<RelationshipDto?>
{
    public Guid Id { get; set; }
}

public class GetRelationshipsForPersonQuery : IRequest<IEnumerable<RelationshipDto>>
{
    public Guid PersonId { get; set; }
}

public class GetFamilyTreeQuery : IRequest<object>
{
    public Guid FamilyId { get; set; }
    public Guid? PersonId { get; set; }
    public int Depth { get; set; } = 2;
}

public class GetPersonTreeQuery : IRequest<object>
{
    public Guid PersonId { get; set; }
    public string Direction { get; set; } = "both";
    public int Generations { get; set; } = 3;
}

public class GetFamilyHierarchyQuery : IRequest<object>
{
    public Guid FamilyId { get; set; }
}

public class GetAncestorsQuery : IRequest<IEnumerable<PersonDto>>
{
    public Guid PersonId { get; set; }
}

public class GetAncestorGenerationsQuery : IRequest<IEnumerable<AncestorGenerationDto>>
{
    public Guid PersonId { get; set; }
    public int MaxGenerations { get; set; } = 5;
}

public class GetDescendantsQuery : IRequest<IEnumerable<PersonDto>>
{
    public Guid PersonId { get; set; }
}

public class GetDescendantGenerationsQuery : IRequest<IEnumerable<AncestorGenerationDto>>
{
    public Guid PersonId { get; set; }
    public int MaxGenerations { get; set; } = 5;
}

public class GetFamilyNetworkQuery : IRequest<IEnumerable<AncestorGenerationDto>>
{
    public Guid PersonId { get; set; }
    public int MaxDepth { get; set; } = 3;
}

public class GetSiblingsQuery : IRequest<IEnumerable<PersonDto>>
{
    public Guid PersonId { get; set; }
}

public class GetCousinQuery : IRequest<IEnumerable<PersonDto>>
{
    public Guid PersonId { get; set; }
}

// Address Queries
public class GetAddressesByPersonQuery : IRequest<IEnumerable<AddressDto>>
{
    public Guid PersonId { get; set; }
}

// Document Queries
public class GetDocumentsByPersonQuery : IRequest<IEnumerable<DocumentDto>>
{
    public Guid PersonId { get; set; }
}

public class GetDocumentByIdQuery : IRequest<DocumentDto?>
{
    public Guid Id { get; set; }
}

public class GetDocumentVersionsQuery : IRequest<IEnumerable<DocumentDto>>
{
    public Guid DocumentId { get; set; }
}

public class GetAllDocumentsQuery : IRequest<IEnumerable<DocumentDto>>
{
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public Guid? PersonId { get; set; }
    public string? Search { get; set; }
}

// Dashboard Queries
public class GetDashboardMetricsQuery : IRequest<DashboardMetricsDto>
{
}

// Family Event Queries
public class GetFamilyEventByIdQuery : IRequest<FamilyEventDto?>
{
    public Guid Id { get; set; }
}

public class GetEventsByFamilyQuery : IRequest<IEnumerable<FamilyEventDto>>
{
    public Guid FamilyId { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? SortBy { get; set; }
    public bool Descending { get; set; }
}

public class GetEventsByPersonQuery : IRequest<IEnumerable<FamilyEventDto>>
{
    public Guid PersonId { get; set; }
}

public class GetEventsByTypeQuery : IRequest<IEnumerable<FamilyEventDto>>
{
    public Guid FamilyId { get; set; }
    public FamilyTree.Domain.Enums.EventType EventType { get; set; }
}

public class GetEventTimelineQuery : IRequest<IEnumerable<FamilyEventDto>>
{
    public Guid FamilyId { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

// Marriage Queries
public class GetMarriageByIdQuery : IRequest<MarriageDto?>
{
    public Guid Id { get; set; }
}

public class GetMarriagesByFamilyQuery : IRequest<IEnumerable<MarriageDto>>
{
    public Guid FamilyId { get; set; }
}

public class GetMarriagesByPersonQuery : IRequest<IEnumerable<MarriageDto>>
{
    public Guid PersonId { get; set; }
}

public class GetSpouseQuery : IRequest<PersonDto?>
{
    public Guid PersonId { get; set; }
    public DateTime? AsOfDate { get; set; }
}

// Location Queries
public class GetLocationByIdQuery : IRequest<LocationDto?>
{
    public Guid Id { get; set; }
}

public class GetLocationsByPersonQuery : IRequest<IEnumerable<LocationDto>>
{
    public Guid PersonId { get; set; }
}

public class GetLocationsByTypeQuery : IRequest<IEnumerable<LocationDto>>
{
    public Guid FamilyId { get; set; }
    public string LocationType { get; set; } = string.Empty;
}

public class GetFamilyMigrationMapQuery : IRequest<IEnumerable<LocationDto>>
{
    public Guid FamilyId { get; set; }
}

// Media Queries
public class GetMediaByIdQuery : IRequest<MediaDto?>
{
    public Guid Id { get; set; }
}

public class GetMediaByFamilyQuery : IRequest<IEnumerable<MediaDto>>
{
    public Guid FamilyId { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class GetMediaByPersonQuery : IRequest<IEnumerable<MediaDto>>
{
    public Guid PersonId { get; set; }
}

public class GetMediaByTypeQuery : IRequest<IEnumerable<MediaDto>>
{
    public Guid FamilyId { get; set; }
    public FamilyTree.Domain.Enums.MediaType MediaType { get; set; }
}

// Notification Queries
public class GetNotificationsByUserQuery : IRequest<IEnumerable<NotificationDto>>
{
    public Guid UserId { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class GetUnreadNotificationsQuery : IRequest<IEnumerable<NotificationDto>>
{
    public Guid UserId { get; set; }
}

public class GetNotificationByIdQuery : IRequest<NotificationDto?>
{
    public Guid Id { get; set; }
}

// AuditLog Queries
public class GetAuditLogsByUserQuery : IRequest<IEnumerable<AuditLogDto>>
{
    public Guid UserId { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public class GetAuditLogsByEntityQuery : IRequest<IEnumerable<AuditLogDto>>
{
    public string EntityName { get; set; } = string.Empty;
    public Guid EntityId { get; set; }
}

public class GetAuditLogsByActionQuery : IRequest<IEnumerable<AuditLogDto>>
{
    public Guid FamilyId { get; set; }
    public FamilyTree.Domain.Enums.AuditAction? Action { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

// FamilySharing Queries
public class GetFamilySharingByIdQuery : IRequest<FamilySharingDto?>
{
    public Guid Id { get; set; }
}

public class GetFamilySharingsByFamilyQuery : IRequest<IEnumerable<FamilySharingDto>>
{
    public Guid FamilyId { get; set; }
}

public class GetFamiliesSharededWithUserQuery : IRequest<IEnumerable<FamilySharingDto>>
{
    public Guid UserId { get; set; }
}

public class CheckFamilyAccessQuery : IRequest<FamilyTree.Domain.Enums.FamilyAccessLevel?>
{
    public Guid FamilyId { get; set; }
    public Guid UserId { get; set; }
}
