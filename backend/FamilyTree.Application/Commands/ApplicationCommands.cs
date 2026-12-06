using FamilyTree.Application.DTOs;
using MediatR;

namespace FamilyTree.Application.Commands;

// Family Commands
public class CreateFamilyCommand : IRequest<FamilyDto>
{
    public string FamilyName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? FamilyCode { get; set; }
    public string? Origin { get; set; }
    public string? Country { get; set; }
    public string? Region { get; set; }
    public bool IsPrivate { get; set; } = true;
    public string TimeZoneId { get; set; } = "UTC";
}

public class UpdateFamilyCommand : IRequest<FamilyDto>
{
    public Guid Id { get; set; }
    public string FamilyName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? FamilyCode { get; set; }
    public string? Origin { get; set; }
    public string? Country { get; set; }
    public string? Region { get; set; }
    public bool IsPrivate { get; set; } = true;
    public string? TimeZoneId { get; set; }
}

public class TransferFamilyOwnershipCommand : IRequest<bool>
{
    public Guid Id { get; set; }
    public Guid NewOwnerId { get; set; }
}

public class DeleteFamilyCommand : IRequest<bool>
{
    public Guid Id { get; set; }
}

public class RestoreFamilyCommand : IRequest<bool>
{
    public Guid Id { get; set; }
}

// Person Commands
public class CreatePersonCommand : IRequest<PersonDto>
{
    public Guid FamilyId { get; set; }
    public Guid? BirthFamilyId { get; set; }
    public Guid? OriginalFamilyId { get; set; }
    public List<PersonNameDto>? Names { get; set; }
    public List<PersonFamilyMembershipDto>? FamilyMemberships { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public string LastName { get; set; } = string.Empty;
    public FamilyTree.Domain.Enums.Gender Gender { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public FamilyTree.Domain.Enums.DatePrecision DateOfBirthPrecision { get; set; } = FamilyTree.Domain.Enums.DatePrecision.Exact;
    public string? PlaceOfBirth { get; set; }
    public DateTime? DateOfDeath { get; set; }
    public FamilyTree.Domain.Enums.DatePrecision DateOfDeathPrecision { get; set; } = FamilyTree.Domain.Enums.DatePrecision.Exact;
    public bool IsDeceased { get; set; }
    public string? PlaceOfDeath { get; set; }
    public string? Biography { get; set; }
    public string? Occupation { get; set; }
    public string? Education { get; set; }
    public string? Photo { get; set; }
    public string? Notes { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? ProfileImage { get; set; }
    public bool IsAlive { get; set; }
    public FamilyTree.Domain.Enums.PersonVisibility Visibility { get; set; } = FamilyTree.Domain.Enums.PersonVisibility.FamilyOnly;
    public bool HideDateOfBirth { get; set; }
    public bool HidePhone { get; set; }
    public bool HideEmail { get; set; }
    public bool HideAddress { get; set; }
    public bool HideDocuments { get; set; }
    public bool HideProfile { get; set; }
    public bool ConfirmPossibleDuplicate { get; set; }
}

public class UpdatePersonCommand : IRequest<PersonDto>
{
    public Guid Id { get; set; }
    public Guid? FamilyId { get; set; }
    public Guid? BirthFamilyId { get; set; }
    public Guid? OriginalFamilyId { get; set; }
    public List<PersonNameDto>? Names { get; set; }
    public List<PersonFamilyMembershipDto>? FamilyMemberships { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public string LastName { get; set; } = string.Empty;
    public FamilyTree.Domain.Enums.Gender Gender { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public FamilyTree.Domain.Enums.DatePrecision DateOfBirthPrecision { get; set; } = FamilyTree.Domain.Enums.DatePrecision.Exact;
    public string? PlaceOfBirth { get; set; }
    public DateTime? DateOfDeath { get; set; }
    public FamilyTree.Domain.Enums.DatePrecision DateOfDeathPrecision { get; set; } = FamilyTree.Domain.Enums.DatePrecision.Exact;
    public bool IsDeceased { get; set; }
    public string? PlaceOfDeath { get; set; }
    public string? Biography { get; set; }
    public string? Occupation { get; set; }
    public string? Education { get; set; }
    public string? Photo { get; set; }
    public string? Notes { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? ProfileImage { get; set; }
    public bool IsAlive { get; set; }
    public FamilyTree.Domain.Enums.PersonVisibility Visibility { get; set; } = FamilyTree.Domain.Enums.PersonVisibility.FamilyOnly;
    public bool HideDateOfBirth { get; set; }
    public bool HidePhone { get; set; }
    public bool HideEmail { get; set; }
    public bool HideAddress { get; set; }
    public bool HideDocuments { get; set; }
    public bool HideProfile { get; set; }
    public bool ConfirmPossibleDuplicate { get; set; }
}

public class DeletePersonCommand : IRequest<bool>
{
    public Guid Id { get; set; }
}

public class RestorePersonCommand : IRequest<bool>
{
    public Guid Id { get; set; }
}

public class AddRelatedPersonCommand : IRequest<PersonDto>
{
    public Guid FamilyId { get; set; }
    public Guid ExistingPersonId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public string LastName { get; set; } = string.Empty;
    public FamilyTree.Domain.Enums.Gender Gender { get; set; }
    public FamilyTree.Domain.Enums.RelationshipType RelationshipType { get; set; }
}

public class AddChildWithParentsCommand : IRequest<PersonDto>
{
    public Guid FamilyId { get; set; }
    public Guid FirstParentId { get; set; }
    public Guid SecondParentId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public string LastName { get; set; } = string.Empty;
    public FamilyTree.Domain.Enums.Gender Gender { get; set; }
    public DateTime? BirthDate { get; set; }
}

// Relationship Commands
public class CreateRelationshipCommand : IRequest<RelationshipDto>
{
    public Guid PersonId { get; set; }
    public Guid RelatedPersonId { get; set; }
    public Guid FromPersonId { get; set; }
    public Guid ToPersonId { get; set; }
    public FamilyTree.Domain.Enums.RelationshipType RelationshipType { get; set; }
    public int? RelationshipTypeId { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string? Notes { get; set; }
}

public class UpdateRelationshipCommand : IRequest<RelationshipDto>
{
    public Guid Id { get; set; }
    public FamilyTree.Domain.Enums.RelationshipType RelationshipType { get; set; }
    public int? RelationshipTypeId { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string? Notes { get; set; }
}

public class DeleteRelationshipCommand : IRequest<bool>
{
    public Guid Id { get; set; }
}

// Address Commands
public class CreateAddressCommand : IRequest<AddressDto>
{
    public Guid PersonId { get; set; }
    public string AddressLine1 { get; set; } = string.Empty;
    public string? AddressLine2 { get; set; }
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string PostalCode { get; set; } = string.Empty;
}

public class UpdateAddressCommand : IRequest<AddressDto>
{
    public Guid Id { get; set; }
    public string AddressLine1 { get; set; } = string.Empty;
    public string? AddressLine2 { get; set; }
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string PostalCode { get; set; } = string.Empty;
}

public class DeleteAddressCommand : IRequest<bool>
{
    public Guid Id { get; set; }
}

// Document Commands
public class CreateDocumentCommand : IRequest<DocumentDto>
{
    public Guid PersonId { get; set; }
    public string Category { get; set; } = "Other";
    public string DocumentName { get; set; } = string.Empty;
    public string DocumentType { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public string? Description { get; set; }
    public FamilyTree.Domain.Enums.DocumentAccessLevel AccessLevel { get; set; } = FamilyTree.Domain.Enums.DocumentAccessLevel.FamilyOnly;
}

public class UpdateDocumentCommand : IRequest<DocumentDto>
{
    public Guid Id { get; set; }
    public string Category { get; set; } = "Other";
    public string DocumentName { get; set; } = string.Empty;
    public string DocumentType { get; set; } = string.Empty;
    public string? Description { get; set; }
    public FamilyTree.Domain.Enums.DocumentAccessLevel AccessLevel { get; set; } = FamilyTree.Domain.Enums.DocumentAccessLevel.FamilyOnly;
}

public class DeleteDocumentCommand : IRequest<bool>
{
    public Guid Id { get; set; }
}

public class UploadPersonDocumentCommand : IRequest<DocumentDto>
{
    public Guid PersonId { get; set; }
    public string Category { get; set; } = "Other";
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public byte[] Content { get; set; } = Array.Empty<byte>();
    public string? Description { get; set; }
    public Guid? VersionOfDocumentId { get; set; }
    public FamilyTree.Domain.Enums.DocumentAccessLevel AccessLevel { get; set; } = FamilyTree.Domain.Enums.DocumentAccessLevel.FamilyOnly;
}

// User Commands
public class RegisterUserCommand : IRequest<UserDto>
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
}

public class LoginCommand : IRequest<LoginResponseDto>
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class ResendEmailVerificationCommand : IRequest<bool>
{
    public string Email { get; set; } = string.Empty;
}

public class VerifyEmailCommand : IRequest<bool>
{
    public string Token { get; set; } = string.Empty;
}

public class RequestPasswordResetCommand : IRequest<bool>
{
    public string Email { get; set; } = string.Empty;
}

public class ResetPasswordCommand : IRequest<bool>
{
    public string Token { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
}

public class ChangePasswordCommand : IRequest<bool>
{
    public Guid UserId { get; set; }
    public string CurrentPassword { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
}

public class RefreshSessionCommand : IRequest<LoginResponseDto>
{
    public string RefreshToken { get; set; } = string.Empty;
}

public class LogoutSessionCommand : IRequest<bool>
{
    public string RefreshToken { get; set; } = string.Empty;
}

// Family Event Commands
public class CreateFamilyEventCommand : IRequest<FamilyEventDto>
{
    public Guid FamilyId { get; set; }
    public Guid? PersonId { get; set; }
    public Guid? LocationId { get; set; }
    public FamilyTree.Domain.Enums.EventType EventType { get; set; }
    public DateTime EventDate { get; set; }
    public string? Location { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? CreatedBy { get; set; }
}

public class UpdateFamilyEventCommand : IRequest<FamilyEventDto>
{
    public Guid Id { get; set; }
    public Guid? PersonId { get; set; }
    public Guid? LocationId { get; set; }
    public FamilyTree.Domain.Enums.EventType EventType { get; set; }
    public DateTime EventDate { get; set; }
    public string? Location { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class DeleteFamilyEventCommand : IRequest<bool>
{
    public Guid Id { get; set; }
}

// Marriage Commands
public class CreateMarriageCommand : IRequest<MarriageDto>
{
    public Guid FamilyId { get; set; }
    public Guid Person1Id { get; set; }
    public Guid Person2Id { get; set; }
    public DateTime? MarriageDate { get; set; }
    public string? MarriagePlace { get; set; }
    public FamilyTree.Domain.Enums.MarriageType? MarriageType { get; set; }
    public DateTime? EndDate { get; set; }
    public FamilyTree.Domain.Enums.MarriageEndReason? EndReason { get; set; }
    public string? Notes { get; set; }
}

public class UpdateMarriageCommand : IRequest<MarriageDto>
{
    public Guid Id { get; set; }
    public DateTime? MarriageDate { get; set; }
    public string? MarriagePlace { get; set; }
    public FamilyTree.Domain.Enums.MarriageType? MarriageType { get; set; }
    public DateTime? EndDate { get; set; }
    public FamilyTree.Domain.Enums.MarriageEndReason? EndReason { get; set; }
    public string? Notes { get; set; }
}

public class DeleteMarriageCommand : IRequest<bool>
{
    public Guid Id { get; set; }
}

// Location Commands
public class CreateLocationCommand : IRequest<LocationDto>
{
    public Guid FamilyId { get; set; }
    public Guid? PersonId { get; set; }
    public string LocationName { get; set; } = string.Empty;
    public string? Street { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? Village { get; set; }
    public string? State { get; set; }
    public string? Country { get; set; }
    public string? PostalCode { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public DateTime? ResidenceStartDate { get; set; }
    public DateTime? ResidenceEndDate { get; set; }
    public string? LocationType { get; set; }
}

public class UpdateLocationCommand : IRequest<LocationDto>
{
    public Guid Id { get; set; }
    public string LocationName { get; set; } = string.Empty;
    public string? Street { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? Village { get; set; }
    public string? State { get; set; }
    public string? Country { get; set; }
    public string? PostalCode { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public DateTime? ResidenceStartDate { get; set; }
    public DateTime? ResidenceEndDate { get; set; }
}

public class DeleteLocationCommand : IRequest<bool>
{
    public Guid Id { get; set; }
}

// Media Commands
public class CreateMediaCommand : IRequest<MediaDto>
{
    public Guid FamilyId { get; set; }
    public Guid? PersonId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public FamilyTree.Domain.Enums.MediaType MediaType { get; set; }
    public string FilePath { get; set; } = string.Empty;
    public string? ThumbnailPath { get; set; }
    public long FileSizeBytes { get; set; }
    public string? Description { get; set; }
    public string? AlbumName { get; set; }
    public DateTime? CapturedDate { get; set; }
    public string? LocationName { get; set; }
    public string? Tags { get; set; }
    public string? UploadedBy { get; set; }
}

public class UpdateMediaCommand : IRequest<MediaDto>
{
    public Guid Id { get; set; }
    public string? Description { get; set; }
    public string? AlbumName { get; set; }
    public DateTime? CapturedDate { get; set; }
    public string? LocationName { get; set; }
    public string? Tags { get; set; }
    public FamilyTree.Domain.Enums.MediaType? MediaType { get; set; }
}

public class DeleteMediaCommand : IRequest<bool>
{
    public Guid Id { get; set; }
}

// Notification Commands
public class MarkNotificationAsReadCommand : IRequest<bool>
{
    public Guid NotificationId { get; set; }
}

public class DeleteNotificationCommand : IRequest<bool>
{
    public Guid NotificationId { get; set; }
}

// FamilySharing Commands
public class ShareFamilyCommand : IRequest<FamilySharingDto>
{
    public Guid FamilyId { get; set; }
    public Guid SharedWithUserId { get; set; }
    public FamilyTree.Domain.Enums.FamilyAccessLevel AccessLevel { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public string? Notes { get; set; }
}

public class UpdateFamilySharingCommand : IRequest<FamilySharingDto>
{
    public Guid Id { get; set; }
    public FamilyTree.Domain.Enums.FamilyAccessLevel AccessLevel { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public string? Notes { get; set; }
}

public class RemoveFamilySharingCommand : IRequest<bool>
{
    public Guid Id { get; set; }
}
