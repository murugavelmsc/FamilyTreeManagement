using FamilyTree.Application.DTOs;
using FamilyTree.Application.Interfaces;
using FamilyTree.Domain.Entities;
using FamilyTree.Domain.Enums;
using FamilyTree.Infrastructure.Data;
using System.Collections;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using System.Reflection;

namespace FamilyTree.API.Services;

public sealed class FamilyAccessFilter : IAsyncActionFilter
{
    private readonly FamilyTreeDbContext _dbContext;
    private readonly IFamilyAccessService _familyAccessService;
    private readonly Dictionary<Guid, FamilyAccessLevel?> _familyAccessCache = new();
    private readonly Dictionary<Guid, bool> _personVisibilityCache = new();

    public FamilyAccessFilter(FamilyTreeDbContext dbContext, IFamilyAccessService familyAccessService)
    {
        _dbContext = dbContext;
        _familyAccessService = familyAccessService;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        _familyAccessCache.Clear();
        _personVisibilityCache.Clear();

        var controller = GetRouteValue(context, "controller");
        var action = context.ActionDescriptor.RouteValues["action"];
        if (context.HttpContext.User.IsInRole("Admin") ||
            (controller == "Families" && action == "CreateFamily") ||
            (controller == "Families" && action == "RestoreFamily") ||
            (controller == "Persons" && action == "RestorePerson") ||
            (controller == "Relationships" && action == "GetRelationshipTypes") ||
            (controller == "ImportExport" && action == "ExcelTemplate"))
        {
            await next();
            return;
        }

        if (!Guid.TryParse(context.HttpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var userId))
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        var resource = await ResolveResource(context, controller);
        var requiredLevel = GetRequiredLevel(controller, action, context.HttpContext.Request.Method);
        foreach (var familyId in resource.FamilyIds)
        {
            var accessLevel = await GetAccessLevelAsync(familyId, userId, context.HttpContext.RequestAborted);
            if (!accessLevel.HasValue)
            {
                context.Result = new NotFoundResult();
                return;
            }

            if ((int)accessLevel.Value > (int)requiredLevel)
            {
                context.Result = new ForbidResult();
                return;
            }
        }

        foreach (var personId in resource.PersonIds)
        {
            var person = await _dbContext.Persons.AsNoTracking()
                .Include(item => item.FamilyMemberships)
                .FirstOrDefaultAsync(item => item.Id == personId, context.HttpContext.RequestAborted);
            if (person != null && !await CanViewPerson(person, userId))
            {
                context.Result = new NotFoundResult();
                return;
            }

            if (person != null &&
                ((controller == "Addresses" && person.HideAddress) ||
                 (controller == "Documents" && person.HideDocuments)))
            {
                context.Result = new NotFoundResult();
                return;
            }
        }

        if (controller == "Documents")
        {
            if (action == "GetAllDocuments" && resource.PersonIds.Count == 0)
            {
                context.Result = new ForbidResult();
                return;
            }

            foreach (var documentId in resource.ResourceIds)
            {
                if (!await CanViewDocument(documentId, userId, context.HttpContext.RequestAborted))
                {
                    context.Result = new NotFoundResult();
                    return;
                }
            }
        }

        if (controller == "Locations" &&
            resource.ResourceIds.Count > 0 &&
            resource.FamilyIds.Count == 0 &&
            resource.PersonIds.Count == 0)
        {
            context.Result = new NotFoundResult();
            return;
        }

        if (!HttpMethods.IsGet(context.HttpContext.Request.Method) &&
            !HttpMethods.IsHead(context.HttpContext.Request.Method) &&
            resource.FamilyIds.Count == 0)
        {
            context.Result = new NotFoundResult();
            return;
        }

        var executed = await next();
        if (HttpMethods.IsGet(context.HttpContext.Request.Method) ||
            HttpMethods.IsHead(context.HttpContext.Request.Method))
            await FilterPersonAndFamilyResults(executed, userId, resource.FamilyIds);
    }

    private async Task<(HashSet<Guid> FamilyIds, HashSet<Guid> PersonIds, HashSet<Guid> ResourceIds)> ResolveResource(
        ActionExecutingContext context,
        string controller)
    {
        var familyIds = new HashSet<Guid>();
        var personIds = new HashSet<Guid>();
        var resourceIds = new HashSet<Guid>();

        foreach (var pair in context.ActionArguments)
        {
            AddArgumentIds(pair.Key, pair.Value, familyIds, personIds, resourceIds);
        }

        AddGuidRouteValue(context, "familyId", familyIds);
        AddGuidRouteValue(context, "personId", personIds);
        AddGuidRouteValue(context, "id", resourceIds);

        if (controller == "Families")
            familyIds.UnionWith(resourceIds);
        else if (controller == "Persons")
            personIds.UnionWith(resourceIds);
        else if (controller == "Addresses")
        {
            var linkedPersonIds = await _dbContext.Addresses.AsNoTracking()
                .Where(address => resourceIds.Contains(address.Id))
                .Select(address => address.PersonId)
                .ToListAsync(context.HttpContext.RequestAborted);
            personIds.UnionWith(linkedPersonIds);
        }
        else if (controller == "Documents")
        {
            var linkedPersonIds = await _dbContext.Documents.AsNoTracking()
                .Where(document => resourceIds.Contains(document.Id))
                .Select(document => document.PersonId)
                .ToListAsync(context.HttpContext.RequestAborted);
            personIds.UnionWith(linkedPersonIds);
        }
        else if (controller == "Media")
        {
            var media = await _dbContext.Media.AsNoTracking()
                .Where(item => resourceIds.Contains(item.Id))
                .Select(item => new { item.FamilyId, item.PersonId })
                .ToListAsync(context.HttpContext.RequestAborted);
            familyIds.UnionWith(media.Select(item => item.FamilyId));
            personIds.UnionWith(media.Where(item => item.PersonId.HasValue).Select(item => item.PersonId!.Value));
        }
        else if (controller == "FamilyEvents")
        {
            var events = await _dbContext.FamilyEvents.AsNoTracking()
                .Where(item => resourceIds.Contains(item.Id))
                .Select(item => new { item.FamilyId, item.PersonId })
                .ToListAsync(context.HttpContext.RequestAborted);
            familyIds.UnionWith(events.Select(item => item.FamilyId));
            personIds.UnionWith(events.Where(item => item.PersonId.HasValue).Select(item => item.PersonId!.Value));
        }
        else if (controller == "Marriages")
        {
            var marriages = await _dbContext.Marriages.AsNoTracking()
                .Where(item => resourceIds.Contains(item.Id))
                .Select(item => new { item.FamilyId, item.Person1Id, item.Person2Id })
                .ToListAsync(context.HttpContext.RequestAborted);
            familyIds.UnionWith(marriages.Select(item => item.FamilyId));
            personIds.UnionWith(marriages.SelectMany(item => new[] { item.Person1Id, item.Person2Id }));
        }
        else if (controller == "Locations")
        {
            var locations = await _dbContext.Locations.AsNoTracking()
                .Where(item => resourceIds.Contains(item.Id))
                .Select(item => new { item.FamilyId, item.PersonId })
                .ToListAsync(context.HttpContext.RequestAborted);
            familyIds.UnionWith(locations.Select(item => item.FamilyId));
            personIds.UnionWith(locations.Where(item => item.PersonId.HasValue)
                .Select(item => item.PersonId!.Value));
        }
        else if (controller == "Relationships")
        {
            var relationships = await _dbContext.Relationships.AsNoTracking()
                .Where(relationship => resourceIds.Contains(relationship.Id))
                .ToListAsync(context.HttpContext.RequestAborted);
            foreach (var relationship in relationships)
            {
                personIds.Add(relationship.PersonId);
                personIds.Add(relationship.RelatedPersonId);
            }
        }

        if (personIds.Count > 0)
        {
            var persons = await _dbContext.Persons.AsNoTracking()
                .Include(person => person.FamilyMemberships)
                .Where(person => personIds.Contains(person.Id))
                .ToListAsync(context.HttpContext.RequestAborted);
            foreach (var person in persons)
            {
                var hasScopedMarriageMembership = controller == "Marriages" &&
                    person.FamilyMemberships.Any(membership =>
                        familyIds.Contains(membership.FamilyId) && !membership.IsDeleted);
                if (!hasScopedMarriageMembership)
                    familyIds.Add(person.FamilyId);
            }
        }

        return (familyIds, personIds, resourceIds);
    }

    private static void AddArgumentIds(
        string argumentName,
        object? value,
        HashSet<Guid> familyIds,
        HashSet<Guid> personIds,
        HashSet<Guid> resourceIds,
        int depth = 0)
    {
        if (value == null || depth > 5)
            return;

        if (value is Guid id)
        {
            AddNamedGuid(argumentName, id, familyIds, personIds, resourceIds);
            return;
        }

        if (value is string)
            return;

        if (value is IEnumerable values)
        {
            foreach (var item in values)
                AddArgumentIds(argumentName, item, familyIds, personIds, resourceIds, depth + 1);
            return;
        }

        foreach (var property in value.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public))
        {
            var propertyValue = property.GetValue(value);
            if (propertyValue is Guid propertyId)
                AddNamedGuid(property.Name, propertyId, familyIds, personIds, resourceIds);
            else if (propertyValue is IEnumerable || propertyValue?.GetType().Namespace?.StartsWith("FamilyTree.", StringComparison.Ordinal) == true)
                AddArgumentIds(property.Name, propertyValue, familyIds, personIds, resourceIds, depth + 1);
        }
    }

    private static void AddNamedGuid(
        string name,
        Guid id,
        HashSet<Guid> familyIds,
        HashSet<Guid> personIds,
        HashSet<Guid> resourceIds)
    {
        if (id == Guid.Empty)
            return;

        if (name.Equals("familyId", StringComparison.OrdinalIgnoreCase) ||
            name.EndsWith("FamilyId", StringComparison.OrdinalIgnoreCase))
            familyIds.Add(id);
        else if (name.Equals("personId", StringComparison.OrdinalIgnoreCase) ||
                 name.Equals("person1Id", StringComparison.OrdinalIgnoreCase) ||
                 name.Equals("person2Id", StringComparison.OrdinalIgnoreCase) ||
                 name.EndsWith("PersonId", StringComparison.OrdinalIgnoreCase) ||
                 name.EndsWith("PersonIds", StringComparison.OrdinalIgnoreCase))
            personIds.Add(id);
        else if (name.Equals("id", StringComparison.OrdinalIgnoreCase))
            resourceIds.Add(id);
    }

    private static void AddGuidRouteValue(ActionExecutingContext context, string name, HashSet<Guid> values)
    {
        if (Guid.TryParse(GetRouteValue(context, name), out var id) && id != Guid.Empty)
            values.Add(id);
    }

    private static string GetRouteValue(ActionExecutingContext context, string name) =>
        context.RouteData.Values.TryGetValue(name, out var value)
            ? value?.ToString() ?? string.Empty
            : string.Empty;

    private static FamilyAccessLevel GetRequiredLevel(string controller, string? action, string method)
    {
        if (controller == "ImportExport")
            return action == "Export" ? FamilyAccessLevel.FamilyAdmin : FamilyAccessLevel.Editor;

        if (HttpMethods.IsGet(method))
            return FamilyAccessLevel.Guest;

        if (controller == "Families")
            return HttpMethods.IsDelete(method) ? FamilyAccessLevel.FamilyOwner : FamilyAccessLevel.Editor;

        if (controller == "Persons")
        {
            if (HttpMethods.IsPost(method))
                return FamilyAccessLevel.Contributor;
            if (HttpMethods.IsDelete(method))
                return FamilyAccessLevel.FamilyAdmin;
            return FamilyAccessLevel.Editor;
        }

        if (controller is "Addresses" or "Documents")
        {
            if (HttpMethods.IsPost(method))
                return FamilyAccessLevel.Contributor;
            if (HttpMethods.IsDelete(method))
                return FamilyAccessLevel.FamilyAdmin;
            return FamilyAccessLevel.Editor;
        }

        if (controller is "Marriages" or "FamilyEvents")
        {
            if (HttpMethods.IsPost(method))
                return FamilyAccessLevel.Contributor;
            return FamilyAccessLevel.Editor;
        }

        if (controller == "Media")
        {
            if (HttpMethods.IsPost(method))
                return FamilyAccessLevel.Contributor;
            if (HttpMethods.IsDelete(method))
                return FamilyAccessLevel.Editor;
            return FamilyAccessLevel.Editor;
        }

        if (controller == "Locations")
        {
            if (HttpMethods.IsPost(method))
                return FamilyAccessLevel.Editor;
            return FamilyAccessLevel.Editor;
        }

        if (controller == "Relationships")
        {
            if (action == "ConfirmRelationships" || HttpMethods.IsPut(method) || HttpMethods.IsDelete(method))
                return FamilyAccessLevel.Editor;
            return FamilyAccessLevel.Contributor;
        }

        return FamilyAccessLevel.Guest;
    }

    private async Task FilterPersonAndFamilyResults(
        ActionExecutedContext executed,
        Guid userId,
        IReadOnlySet<Guid> scopedFamilyIds)
    {
        if (executed.Result is not ObjectResult result || result.Value == null)
            return;

        if (result.Value is FamilyDto family)
        {
            if (!await CanViewFamily(family, userId))
                executed.Result = new NotFoundResult();
            return;
        }

        if (result.Value is RelationshipPathDto relationshipPath && relationshipPath.Found)
        {
            foreach (var step in relationshipPath.Path)
            {
                var pathPerson = await _dbContext.Persons.AsNoTracking()
                    .Include(item => item.FamilyMemberships)
                    .FirstOrDefaultAsync(item => item.Id == step.PersonId);
                if (pathPerson == null || !await CanViewPerson(pathPerson, userId))
                {
                    result.Value = new RelationshipPathDto
                    {
                        Found = false,
                        RelationshipLabel = "No recorded connection",
                        Summary = "No recorded relationship path was found between these family members."
                    };
                    return;
                }
            }
            return;
        }

        if (result.Value is PersonDto person)
        {
            if (!await CanViewPerson(person, userId))
                executed.Result = new NotFoundResult();
            else
                await RedactPerson(person, userId);
            return;
        }

        if (result.Value is DocumentDto document)
        {
            if (!await CanViewDocument(document, userId))
                executed.Result = new NotFoundResult();
            return;
        }

        if (result.Value is MediaDto media)
        {
            if (!await CanViewMedia(media, userId))
                executed.Result = new NotFoundResult();
            return;
        }

        if (result.Value is FamilyEventDto familyEvent)
        {
            if (!await CanViewFamilyEvent(familyEvent, userId))
                executed.Result = new NotFoundResult();
            return;
        }

        if (result.Value is LocationDto location)
        {
            if (!await CanViewLocation(location, userId))
                executed.Result = new NotFoundResult();
            else
                await RedactLocation(location, userId);
            return;
        }

        if (result.Value is IEnumerable<AncestorGenerationDto> generations)
        {
            var visibleGenerations = new List<AncestorGenerationDto>();
            foreach (var generation in generations)
            {
                var visiblePeople = new List<PersonDto>();
                foreach (var item in generation.Persons)
                {
                    if (await CanViewPerson(item, userId))
                    {
                        await RedactPerson(item, userId);
                        visiblePeople.Add(item);
                    }
                }
                generation.Persons = visiblePeople;
                visibleGenerations.Add(generation);
            }
            result.Value = visibleGenerations;
            return;
        }

        if (result.Value is IEnumerable<FamilyDto> families)
        {
            var visible = new List<FamilyDto>();
            foreach (var item in families)
            {
                if (await CanViewFamily(item, userId))
                    visible.Add(item);
            }
            result.Value = visible;
            return;
        }

        if (result.Value is IEnumerable<PersonDto> persons)
        {
            var visible = new List<PersonDto>();
            foreach (var item in persons)
            {
                if (await CanViewPerson(item, userId))
                {
                    await RedactPerson(item, userId);
                    visible.Add(item);
                }
            }
            result.Value = visible;
            return;
        }

        if (result.Value is IEnumerable<DocumentDto> documents)
        {
            var visible = new List<DocumentDto>();
            foreach (var item in documents)
            {
                if (await CanViewDocument(item, userId))
                    visible.Add(item);
            }
            result.Value = visible;
            return;
        }

        if (result.Value is IEnumerable<MediaDto> mediaItems)
        {
            var visible = new List<MediaDto>();
            foreach (var item in mediaItems)
            {
                if (await CanViewMedia(item, userId))
                    visible.Add(item);
            }
            result.Value = visible;
            return;
        }

        if (result.Value is IEnumerable<FamilyEventDto> familyEvents)
        {
            var visible = new List<FamilyEventDto>();
            foreach (var item in familyEvents)
            {
                if (await CanViewFamilyEvent(item, userId))
                    visible.Add(item);
            }
            result.Value = visible;
            return;
        }

        if (result.Value is IEnumerable<LocationDto> locations)
        {
            var visible = new List<LocationDto>();
            foreach (var item in locations)
            {
                if (await CanViewLocation(item, userId))
                {
                    await RedactLocation(item, userId);
                    visible.Add(item);
                }
            }
            result.Value = visible;
        }
    }

    private async Task<bool> CanViewFamily(FamilyDto family, Guid userId)
    {
        var accessLevel = await GetAccessLevelAsync(family.Id, userId);
        return accessLevel.HasValue;
    }

    private async Task<bool> CanViewPerson(PersonDto person, Guid userId)
    {
        if (_personVisibilityCache.TryGetValue(person.Id, out var cachedResult))
            return cachedResult;

        var entity = await _dbContext.Persons.AsNoTracking()
            .Include(item => item.FamilyMemberships)
            .FirstOrDefaultAsync(item => item.Id == person.Id);
        var canView = entity != null && await CanViewPerson(entity, userId);
        _personVisibilityCache[person.Id] = canView;
        return canView;
    }

    private async Task<bool> CanViewPerson(Person person, Guid userId)
    {
        if (_personVisibilityCache.TryGetValue(person.Id, out var cachedResult))
            return cachedResult;

        var familyIds = person.FamilyMemberships
            .Where(membership => !membership.IsDeleted)
            .Select(membership => membership.FamilyId)
            .Append(person.FamilyId)
            .Distinct();
        var accessLevels = new List<FamilyAccessLevel>();
        foreach (var familyId in familyIds)
        {
            var accessLevel = await GetAccessLevelAsync(familyId, userId);
            if (accessLevel.HasValue)
                accessLevels.Add(accessLevel.Value);
        }

        if (accessLevels.Count == 0)
        {
            _personVisibilityCache[person.Id] = false;
            return false;
        }

        var highestAccess = accessLevels.Min();
        var canView = person.Visibility switch
        {
            PersonVisibility.Public => true,
            PersonVisibility.FamilyOnly => highestAccess <= FamilyAccessLevel.Viewer,
            PersonVisibility.Restricted => highestAccess <= FamilyAccessLevel.Editor,
            PersonVisibility.Private => highestAccess <= FamilyAccessLevel.FamilyAdmin,
            _ => false
        };
        _personVisibilityCache[person.Id] = canView;
        return canView;
    }

    private async Task<bool> CanViewDocument(Guid documentId, Guid userId, CancellationToken cancellationToken)
    {
        var document = await _dbContext.Documents.AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == documentId, cancellationToken);
        if (document == null)
            return true;

        var person = await _dbContext.Persons.AsNoTracking()
            .Include(item => item.FamilyMemberships)
            .FirstOrDefaultAsync(item => item.Id == document.PersonId, cancellationToken);
        if (person == null || person.HideDocuments || !await CanViewPerson(person, userId))
            return false;

        var familyIds = person.FamilyMemberships
            .Where(membership => !membership.IsDeleted)
            .Select(membership => membership.FamilyId)
            .Append(person.FamilyId)
            .Distinct();
        var accessLevels = new List<FamilyAccessLevel>();
        foreach (var familyId in familyIds)
        {
            var accessLevel = await GetAccessLevelAsync(familyId, userId, cancellationToken);
            if (accessLevel.HasValue)
                accessLevels.Add(accessLevel.Value);
        }

        if (accessLevels.Count == 0)
            return false;

        var highestAccess = accessLevels.Min();
        return document.AccessLevel switch
        {
            DocumentAccessLevel.FamilyOnly => highestAccess <= FamilyAccessLevel.Viewer,
            DocumentAccessLevel.EditorsOnly => highestAccess <= FamilyAccessLevel.Editor,
            DocumentAccessLevel.Private => highestAccess <= FamilyAccessLevel.FamilyAdmin,
            _ => false
        };
    }

    private async Task<bool> CanViewDocument(DocumentDto document, Guid userId)
    {
        var person = await _dbContext.Persons.AsNoTracking()
            .Include(item => item.FamilyMemberships)
            .FirstOrDefaultAsync(item => item.Id == document.PersonId);
        if (person == null || person.HideDocuments || !await CanViewPerson(person, userId))
            return false;

        var familyIds = person.FamilyMemberships
            .Where(membership => !membership.IsDeleted)
            .Select(membership => membership.FamilyId)
            .Append(person.FamilyId)
            .Distinct();
        var accessLevels = new List<FamilyAccessLevel>();
        foreach (var familyId in familyIds)
        {
            var accessLevel = await GetAccessLevelAsync(familyId, userId);
            if (accessLevel.HasValue)
                accessLevels.Add(accessLevel.Value);
        }

        if (accessLevels.Count == 0)
            return false;

        var highestAccess = accessLevels.Min();
        return document.AccessLevel switch
        {
            DocumentAccessLevel.FamilyOnly => highestAccess <= FamilyAccessLevel.Viewer,
            DocumentAccessLevel.EditorsOnly => highestAccess <= FamilyAccessLevel.Editor,
            DocumentAccessLevel.Private => highestAccess <= FamilyAccessLevel.FamilyAdmin,
            _ => false
        };
    }

    private async Task<bool> CanViewMedia(MediaDto media, Guid userId)
    {
        var familyAccess = await GetAccessLevelAsync(media.FamilyId, userId);
        if (!familyAccess.HasValue)
            return false;
        if (!media.PersonId.HasValue)
            return true;

        var person = await _dbContext.Persons.AsNoTracking()
            .Include(item => item.FamilyMemberships)
            .FirstOrDefaultAsync(item => item.Id == media.PersonId.Value);
        return person != null && !person.HideProfile && await CanViewPerson(person, userId);
    }

    private async Task<bool> CanViewFamilyEvent(FamilyEventDto familyEvent, Guid userId)
    {
        if (!(await GetAccessLevelAsync(familyEvent.FamilyId, userId)).HasValue)
            return false;
        if (!familyEvent.PersonId.HasValue)
            return true;

        var person = await _dbContext.Persons.AsNoTracking()
            .Include(item => item.FamilyMemberships)
            .FirstOrDefaultAsync(item => item.Id == familyEvent.PersonId.Value);
        return person != null && !person.HideProfile && await CanViewPerson(person, userId);
    }

    private async Task<bool> CanViewLocation(LocationDto location, Guid userId)
    {
        var accessLevel = await GetAccessLevelAsync(location.FamilyId, userId);
        if (!accessLevel.HasValue)
            return false;

        if (!location.PersonId.HasValue)
            return true;

        var person = await _dbContext.Persons.AsNoTracking()
            .Include(item => item.FamilyMemberships)
            .FirstOrDefaultAsync(item => item.Id == location.PersonId.Value);
        return person != null &&
               !person.HideAddress &&
               (person.FamilyId == location.FamilyId ||
                person.FamilyMemberships.Any(membership =>
                    membership.FamilyId == location.FamilyId && !membership.IsDeleted)) &&
               await CanViewPerson(person, userId);
    }

    private async Task RedactLocation(LocationDto location, Guid userId)
    {
        if (!location.PersonId.HasValue)
            return;

        var person = await _dbContext.Persons.AsNoTracking()
            .Include(item => item.FamilyMemberships)
            .FirstOrDefaultAsync(item => item.Id == location.PersonId.Value);
        if (person == null)
            return;

        var accessLevel = await GetAccessLevelAsync(location.FamilyId, userId);
        if (accessLevel.HasValue && (int)accessLevel.Value >= (int)FamilyAccessLevel.Viewer)
        {
            location.Street = null;
            location.Address = null;
            location.PostalCode = null;
            location.Latitude = null;
            location.Longitude = null;
        }
    }

    private async Task<FamilyAccessLevel?> GetAccessLevelAsync(
        Guid familyId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (_familyAccessCache.TryGetValue(familyId, out var cachedAccessLevel))
            return cachedAccessLevel;

        var accessLevel = await _familyAccessService.GetAccessLevelAsync(familyId, userId, cancellationToken);
        _familyAccessCache[familyId] = accessLevel;
        return accessLevel;
    }

    private async Task RedactPerson(PersonDto person, Guid userId)
    {
        var visibleMemberships = new List<PersonFamilyMembershipDto>();
        foreach (var membership in person.FamilyMemberships)
        {
            if (await GetAccessLevelAsync(membership.FamilyId, userId) is not null)
                visibleMemberships.Add(membership);
        }
        person.FamilyMemberships = visibleMemberships;

        if (person.BirthFamilyId.HasValue &&
            await GetAccessLevelAsync(person.BirthFamilyId.Value, userId) is null)
            person.BirthFamilyId = null;
        if (person.OriginalFamilyId.HasValue &&
            await GetAccessLevelAsync(person.OriginalFamilyId.Value, userId) is null)
            person.OriginalFamilyId = null;
        if (person.LineageFamilyId.HasValue &&
            await GetAccessLevelAsync(person.LineageFamilyId.Value, userId) is null)
            person.LineageFamilyId = null;

        if (person.HideProfile)
        {
            person.BirthFamilyId = null;
            person.OriginalFamilyId = null;
            person.LineageFamilyId = null;
            person.FirstName = "Private person";
            person.MiddleName = null;
            person.LastName = string.Empty;
            person.DisplayName = "Private person";
            person.Gender = Gender.Other;
            person.DateOfBirth = null;
            person.Age = null;
            person.PlaceOfBirth = null;
            person.DateOfDeath = null;
            person.PlaceOfDeath = null;
            person.Biography = null;
            person.Occupation = null;
            person.Education = null;
            person.Photo = null;
            person.ProfileImage = null;
            person.Email = null;
            person.Phone = null;
            person.Notes = null;
            person.Names.Clear();
            person.FamilyMemberships.Clear();
            return;
        }

        if (person.HideDateOfBirth)
        {
            person.DateOfBirth = null;
            person.Age = null;
        }
        if (person.HideEmail)
            person.Email = null;
        if (person.HidePhone)
            person.Phone = null;
    }
}
