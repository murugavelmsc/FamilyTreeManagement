using AutoMapper;
using FamilyTree.Application.Commands;
using FamilyTree.Application.DTOs;
using FamilyTree.Domain.Entities;

namespace FamilyTree.Application.Mappings;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        // Family Mappings
        CreateMap<Family, FamilyDto>();
        CreateMap<CreateFamilyDto, Family>();
        CreateMap<UpdateFamilyDto, Family>();

        // Person Mappings
        CreateMap<Person, PersonDto>()
            .ForMember(dest => dest.Age, opt => opt.MapFrom(src => Person.CalculateAge(src.DateOfBirth)))
            .ForMember(dest => dest.BirthFamilyId, opt => opt.MapFrom(src => src.BirthFamilyId ?? src.OriginalFamilyId ?? src.FamilyId))
            .ForMember(dest => dest.LineageFamilyId, opt => opt.MapFrom(src => src.OriginalFamilyId ?? src.BirthFamilyId ?? src.FamilyId));
        CreateMap<CreatePersonDto, Person>();
        CreateMap<UpdatePersonDto, Person>();

        // Relationship Mappings
        CreateMap<Relationship, RelationshipDto>();
        CreateMap<CreateRelationshipDto, Relationship>();
        CreateMap<UpdateRelationshipDto, Relationship>();

        // Address Mappings
        CreateMap<Address, AddressDto>();
        CreateMap<CreateAddressDto, Address>();
        CreateMap<UpdateAddressDto, Address>();

        // Document Mappings
        CreateMap<Document, DocumentDto>();
        CreateMap<CreateDocumentDto, Document>();
        CreateMap<UpdateDocumentDto, Document>();

        // User Mappings
        CreateMap<User, UserDto>();
        CreateMap<CreateUserDto, User>();

        // Marriage Mappings
        CreateMap<Marriage, MarriageDto>()
            .ForMember(dest => dest.WeddingDate, opt => opt.MapFrom(src => src.WeddingDate))
            .ForMember(dest => dest.WeddingLocation, opt => opt.MapFrom(src => src.WeddingLocation))
            .ForMember(dest => dest.MaritalStatus, opt => opt.MapFrom(src => src.MaritalStatus));
        CreateMap<CreateMarriageCommand, Marriage>();
        CreateMap<UpdateMarriageCommand, Marriage>();

        // Location Mappings
        CreateMap<Location, LocationDto>();
        CreateMap<CreateLocationCommand, Location>();
        CreateMap<UpdateLocationCommand, Location>();

        // Media Mappings
        CreateMap<Media, MediaDto>();
        CreateMap<CreateMediaCommand, Media>();
        CreateMap<UpdateMediaCommand, Media>();

        // FamilyEvent Mappings
        CreateMap<FamilyEvent, FamilyEventDto>()
            .ForMember(dest => dest.LocationName, opt => opt.MapFrom(src => src.LocationEntity == null ? null : src.LocationEntity.LocationName))
            .ForMember(dest => dest.PersonName, opt => opt.MapFrom(src => src.Person == null ? null : src.Person.DisplayName))
            .ForMember(dest => dest.CreatedByUser, opt => opt.MapFrom(src => src.CreatedBy));
        CreateMap<CreateFamilyEventCommand, FamilyEvent>();
        CreateMap<UpdateFamilyEventCommand, FamilyEvent>();

        // Notification Mappings
        CreateMap<Notification, NotificationDto>();

        // AuditLog Mappings
        CreateMap<AuditLog, AuditLogDto>()
            .ForMember(dest => dest.UserEmail, opt => opt.MapFrom(src => src.User == null ? null : src.User.Email));

        // FamilySharing Mappings
        CreateMap<FamilySharing, FamilySharingDto>()
            .ForMember(dest => dest.SharedWithUserEmail, opt => opt.MapFrom(src => src.SharedWithUser!.Email))
            .ForMember(dest => dest.FamilyName, opt => opt.MapFrom(src => src.Family!.FamilyName));
    }
}
