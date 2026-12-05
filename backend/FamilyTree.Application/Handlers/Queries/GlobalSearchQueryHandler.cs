using FamilyTree.Application.DTOs;
using FamilyTree.Application.Interfaces;
using FamilyTree.Application.Queries;
using FamilyTree.Domain.Entities;
using FamilyTree.Domain.Enums;
using FamilyTree.Domain.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace FamilyTree.Application.Handlers.Queries;

public class GlobalFamilySearchQueryHandler : IRequestHandler<GlobalFamilySearchQuery, IEnumerable<GlobalSearchResultDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService? _currentUserService;
    private readonly IFamilyAccessService? _familyAccessService;
    private readonly IConfiguration? _configuration;

    public GlobalFamilySearchQueryHandler(
        IUnitOfWork unitOfWork,
        ICurrentUserService? currentUserService = null,
        IFamilyAccessService? familyAccessService = null,
        IConfiguration? configuration = null)
    {
        _unitOfWork = unitOfWork;
        _currentUserService = currentUserService;
        _familyAccessService = familyAccessService;
        _configuration = configuration;
    }

    public async Task<IEnumerable<GlobalSearchResultDto>> Handle(GlobalFamilySearchQuery request, CancellationToken cancellationToken)
    {
        var term = request.SearchTerm.Trim();
        var peopleQuery = _unitOfWork.Repository<Person>().GetQueryable()
            .Include(person => person.FamilyMemberships)
            .Include(person => person.Locations)
            .Include(person => person.Documents)
            .Include(person => person.RelationshipsAsSource)
                .ThenInclude(relationship => relationship.RelatedPerson)
            .Include(person => person.RelationshipsAsTarget)
                .ThenInclude(relationship => relationship.Person);

        if (!string.IsNullOrWhiteSpace(term))
        {
            var events = _unitOfWork.Repository<FamilyEvent>().GetQueryable();
            var fullTextTerms = term.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Select(word => new string(word.Where(char.IsLetterOrDigit).ToArray()))
                .Where(word => word.Length > 0)
                .ToArray();
            var matchingRelationshipTypes = Enum.GetValues<RelationshipType>()
                .Where(value => value.ToString().Contains(term, StringComparison.OrdinalIgnoreCase))
                .ToArray();
            var matchingEventTypes = Enum.GetValues<EventType>()
                .Where(value => value.ToString().Contains(term, StringComparison.OrdinalIgnoreCase))
                .ToArray();
            if (_configuration?.GetValue<bool>("Search:UseSqlServerFullText") == true && fullTextTerms.Length > 0)
            {
                var fullTextCondition = string.Join(" AND ", fullTextTerms.Select(word => $"\"{word}*\""));
                peopleQuery = peopleQuery.Where(person =>
                    EF.Functions.Contains(person.FirstName, fullTextCondition) ||
                    EF.Functions.Contains(person.MiddleName!, fullTextCondition) ||
                    EF.Functions.Contains(person.LastName, fullTextCondition) ||
                    EF.Functions.Contains(person.Biography!, fullTextCondition) ||
                    EF.Functions.Contains(person.Occupation!, fullTextCondition) ||
                    EF.Functions.Contains(person.Education!, fullTextCondition) ||
                    (!person.HideEmail && (person.Email ?? string.Empty).Contains(term)) ||
                    (person.Family != null && person.Family.FamilyName.Contains(term)) ||
                    person.Locations.Any(location =>
                        location.LocationName.Contains(term) ||
                        (location.City ?? string.Empty).Contains(term) ||
                        (location.State ?? string.Empty).Contains(term) ||
                        (location.Country ?? string.Empty).Contains(term) ||
                        (location.Village ?? string.Empty).Contains(term)) ||
                    person.Documents.Any(document =>
                        document.DocumentName.Contains(term) ||
                        document.DocumentType.Contains(term) ||
                        (document.Description ?? string.Empty).Contains(term)) ||
                    person.RelationshipsAsSource.Any(relationship => relationship.RelatedPerson != null &&
                        (relationship.RelatedPerson.FirstName.Contains(term) ||
                         relationship.RelatedPerson.LastName.Contains(term))) ||
                    person.RelationshipsAsTarget.Any(relationship => relationship.Person != null &&
                        (relationship.Person.FirstName.Contains(term) ||
                         relationship.Person.LastName.Contains(term))) ||
                    person.RelationshipsAsSource.Any(relationship => matchingRelationshipTypes.Contains(relationship.RelationshipType)) ||
                    person.RelationshipsAsTarget.Any(relationship => matchingRelationshipTypes.Contains(relationship.RelationshipType)) ||
                    events.Any(eventItem => eventItem.PersonId == person.Id && matchingEventTypes.Contains(eventItem.EventType)) ||
                    events.Any(eventItem => eventItem.FamilyId == person.FamilyId && matchingEventTypes.Contains(eventItem.EventType)) ||
                    events.Any(eventItem => eventItem.PersonId == person.Id &&
                        (eventItem.Title.Contains(term) ||
                         (eventItem.Description ?? string.Empty).Contains(term))) ||
                    events.Any(eventItem => eventItem.FamilyId == person.FamilyId &&
                        (eventItem.Title.Contains(term) ||
                         (eventItem.Description ?? string.Empty).Contains(term))));
            }
            else
            {
                peopleQuery = peopleQuery.Where(person =>
                    person.FirstName.Contains(term) ||
                    (person.MiddleName ?? string.Empty).Contains(term) ||
                    person.LastName.Contains(term) ||
                    (person.Biography ?? string.Empty).Contains(term) ||
                    (person.Occupation ?? string.Empty).Contains(term) ||
                    (person.Education ?? string.Empty).Contains(term) ||
                    (person.Family != null && person.Family.FamilyName.Contains(term)) ||
                    (!person.HideEmail && (person.Email ?? string.Empty).Contains(term)) ||
                    person.Locations.Any(location =>
                        location.LocationName.Contains(term) ||
                        (location.City ?? string.Empty).Contains(term) ||
                        (location.State ?? string.Empty).Contains(term) ||
                        (location.Country ?? string.Empty).Contains(term) ||
                        (location.Village ?? string.Empty).Contains(term)) ||
                    person.Documents.Any(document =>
                        document.DocumentName.Contains(term) ||
                        document.DocumentType.Contains(term) ||
                        (document.Description ?? string.Empty).Contains(term)) ||
                    person.RelationshipsAsSource.Any(relationship => relationship.RelatedPerson != null &&
                        (relationship.RelatedPerson.FirstName.Contains(term) ||
                         relationship.RelatedPerson.LastName.Contains(term))) ||
                    person.RelationshipsAsTarget.Any(relationship => relationship.Person != null &&
                        (relationship.Person.FirstName.Contains(term) ||
                         relationship.Person.LastName.Contains(term))) ||
                    person.RelationshipsAsSource.Any(relationship => matchingRelationshipTypes.Contains(relationship.RelationshipType)) ||
                    person.RelationshipsAsTarget.Any(relationship => matchingRelationshipTypes.Contains(relationship.RelationshipType)) ||
                    events.Any(eventItem => eventItem.PersonId == person.Id && matchingEventTypes.Contains(eventItem.EventType)) ||
                    events.Any(eventItem => eventItem.FamilyId == person.FamilyId && matchingEventTypes.Contains(eventItem.EventType)) ||
                    events.Any(eventItem => eventItem.PersonId == person.Id &&
                        (eventItem.Title.Contains(term) ||
                         (eventItem.Description ?? string.Empty).Contains(term))) ||
                    events.Any(eventItem => eventItem.FamilyId == person.FamilyId &&
                        (eventItem.Title.Contains(term) ||
                         (eventItem.Description ?? string.Empty).Contains(term))));
            }
        }

        var people = await peopleQuery.ToListAsync(cancellationToken);
        var accessibleFamiliesByPerson = new Dictionary<Guid, HashSet<Guid>>();
        var currentUserService = _currentUserService;
        var familyAccessService = _familyAccessService;
        var accessFilteringEnabled = currentUserService != null && familyAccessService != null;
        if (currentUserService is not null && familyAccessService is not null)
        {
            var hasUserId = Guid.TryParse(currentUserService.UserId, out var userId);
            if (!hasUserId && !currentUserService.IsPlatformAdmin)
                return Array.Empty<GlobalSearchResultDto>();

            var accessibleFamilyIds = currentUserService.IsPlatformAdmin
                ? (await _unitOfWork.Repository<Family>().GetQueryable().Select(family => family.Id).ToListAsync(cancellationToken)).ToHashSet()
                : new HashSet<Guid>();

            foreach (var person in people)
            {
                var personFamilyIds = person.FamilyMemberships
                    .Where(membership => !membership.IsDeleted)
                    .Select(membership => membership.FamilyId)
                    .Append(person.FamilyId)
                    .Distinct();
                var personAccessibleFamilies = new HashSet<Guid>();
                foreach (var familyId in personFamilyIds)
                {
                    if (currentUserService.IsPlatformAdmin ||
                        (hasUserId && await familyAccessService.GetAccessLevelAsync(familyId, userId, cancellationToken) is not null))
                    {
                        personAccessibleFamilies.Add(familyId);
                        accessibleFamilyIds.Add(familyId);
                    }
                }

                var accessLevels = new List<FamilyAccessLevel>();
                foreach (var familyId in personAccessibleFamilies)
                {
                    var level = currentUserService.IsPlatformAdmin
                        ? FamilyAccessLevel.FamilyOwner
                        : await familyAccessService.GetAccessLevelAsync(familyId, userId, cancellationToken);
                    if (level.HasValue)
                        accessLevels.Add(level.Value);
                }

                if (personAccessibleFamilies.Count > 0 &&
                    !person.HideProfile &&
                    CanViewPerson(person.Visibility, accessLevels.Min()))
                    accessibleFamiliesByPerson[person.Id] = personAccessibleFamilies;
            }

            people = people.Where(person => accessibleFamiliesByPerson.ContainsKey(person.Id)).ToList();
            if (request.FamilyId.HasValue && !accessibleFamilyIds.Contains(request.FamilyId.Value))
                return Array.Empty<GlobalSearchResultDto>();
        }

        if (request.FamilyId.HasValue)
        {
            var spouseFamilyPersonIds = await GetSpouseFamilyPersonIdsAsync(request.FamilyId.Value, people.Select(person => person.Id).ToHashSet(), cancellationToken);
            people = people
                .Where(person =>
                    person.FamilyId == request.FamilyId.Value ||
                    person.BirthFamilyId == request.FamilyId.Value ||
                    person.OriginalFamilyId == request.FamilyId.Value ||
                    person.FamilyMemberships.Any(membership =>
                        membership.FamilyId == request.FamilyId.Value &&
                        !membership.IsDeleted &&
                        membership.MembershipType == MembershipType.Marriage) ||
                    spouseFamilyPersonIds.Contains(person.Id))
                .ToList();
        }
        var personIds = people.Select(person => person.Id).ToHashSet();
        var familyIdsForResults = accessFilteringEnabled
            ? accessibleFamiliesByPerson.Values.SelectMany(families => families).Distinct().ToHashSet()
            : people.Select(person => person.FamilyId).Distinct().ToHashSet();
        if (request.FamilyId.HasValue)
            familyIdsForResults.Add(request.FamilyId.Value);
        var eventsQuery = _unitOfWork.Repository<FamilyEvent>().GetQueryable()
            .Where(eventItem => personIds.Contains(eventItem.PersonId ?? Guid.Empty) ||
                                (request.FamilyId.HasValue && eventItem.FamilyId == request.FamilyId.Value));
        if (accessFilteringEnabled)
            eventsQuery = eventsQuery.Where(eventItem => familyIdsForResults.Contains(eventItem.FamilyId));
        var events = await eventsQuery.ToListAsync(cancellationToken);
        var familyNames = await _unitOfWork.Repository<Family>().GetQueryable()
            .Where(family => familyIdsForResults.Contains(family.Id))
            .ToDictionaryAsync(family => family.Id, family => family.FamilyName, cancellationToken);

        var generations = CalculateGenerations(people, cancellationToken);
        var visiblePersonIds = people.Select(person => person.Id).ToHashSet();
        var results = people.Where(person => Matches(person, term, request, events, generations, visiblePersonIds));

        return results
            .OrderBy(person => person.LastName)
            .ThenBy(person => person.FirstName)
            .Select(person => new GlobalSearchResultDto
            {
                PersonId = person.Id,
                FamilyId = accessibleFamiliesByPerson.TryGetValue(person.Id, out var personFamilyIds)
                    ? (request.FamilyId.HasValue && personFamilyIds.Contains(request.FamilyId.Value)
                        ? request.FamilyId.Value
                        : personFamilyIds.First())
                    : person.FamilyId,
                PersonName = person.DisplayName,
                FamilyName = familyNames.TryGetValue(
                    accessibleFamiliesByPerson.TryGetValue(person.Id, out var accessibleIds)
                        ? (request.FamilyId.HasValue && accessibleIds.Contains(request.FamilyId.Value) ? request.FamilyId.Value : accessibleIds.First())
                        : person.FamilyId,
                    out var familyName) ? familyName : string.Empty,
                DateOfBirth = person.HideDateOfBirth ? null : person.DateOfBirth,
                Occupation = person.Occupation,
                Location = person.HideAddress ? string.Empty : string.Join(", ", person.Locations
                    .Select(location => new[] { location.City, location.State, location.Country }
                        .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value)))
                    .Where(value => !string.IsNullOrWhiteSpace(value))
                    .Distinct()),
                Generation = generations.TryGetValue(person.Id, out var generation) ? generation : null,
                Relationships = person.RelationshipsAsSource
                    .Concat(person.RelationshipsAsTarget)
                    .Where(relationship => !relationship.IsDeleted &&
                        visiblePersonIds.Contains(relationship.PersonId == person.Id
                            ? relationship.RelatedPersonId
                            : relationship.PersonId))
                    .Select(relationship => relationship.RelationshipType.ToString())
                    .Distinct()
                    .ToArray(),
                Events = events
                    .Where(eventItem => eventItem.PersonId == person.Id || eventItem.FamilyId == person.FamilyId)
                    .OrderBy(eventItem => eventItem.EventDate)
                    .Select(eventItem => $"{eventItem.EventType}: {eventItem.Title}")
                    .ToArray()
            })
            .ToList();
    }

    private async Task<HashSet<Guid>> GetSpouseFamilyPersonIdsAsync(Guid familyId, HashSet<Guid> personIds, CancellationToken cancellationToken)
    {
        var activeMarriagePersonIds = await _unitOfWork.Repository<Marriage>().GetQueryable()
            .Where(marriage => !marriage.IsDeleted &&
                (marriage.FamilyId == familyId || personIds.Contains(marriage.Person1Id) || personIds.Contains(marriage.Person2Id)) &&
                (marriage.EndDate == null || marriage.EndDate > DateTime.UtcNow))
            .Select(marriage => new { marriage.Person1Id, marriage.Person2Id })
            .ToListAsync(cancellationToken);

        var marriageMembershipPersonIds = await _unitOfWork.Repository<PersonFamilyMembership>().GetQueryable()
            .Where(membership => !membership.IsDeleted &&
                membership.MembershipType == MembershipType.Marriage &&
                membership.FamilyId == familyId)
            .Select(membership => membership.PersonId)
            .Distinct()
            .ToListAsync(cancellationToken);

        var spouseFamilyPersonIds = new HashSet<Guid>();
        foreach (var marriage in activeMarriagePersonIds)
        {
            spouseFamilyPersonIds.Add(marriage.Person1Id);
            spouseFamilyPersonIds.Add(marriage.Person2Id);
        }

        foreach (var personId in marriageMembershipPersonIds)
        {
            spouseFamilyPersonIds.Add(personId);
        }

        return spouseFamilyPersonIds;
    }

    private static bool Matches(
        Person person,
        string term,
        GlobalFamilySearchQuery request,
        IReadOnlyCollection<FamilyEvent> events,
        IReadOnlyDictionary<Guid, int> generations,
        IReadOnlySet<Guid> visiblePersonIds)
    {
        if (request.DateOfBirth.HasValue &&
            (person.HideDateOfBirth || person.DateOfBirth?.Date != request.DateOfBirth.Value.Date))
            return false;
        if (request.RelationshipType.HasValue && !person.RelationshipsAsSource.Concat(person.RelationshipsAsTarget)
                .Any(relationship => !relationship.IsDeleted &&
                    relationship.RelationshipType == request.RelationshipType.Value &&
                    visiblePersonIds.Contains(relationship.PersonId == person.Id
                        ? relationship.RelatedPersonId
                        : relationship.PersonId)))
            return false;
        if (request.Generation.HasValue && (!generations.TryGetValue(person.Id, out var generation) || generation != request.Generation.Value))
            return false;

        if (string.IsNullOrWhiteSpace(term))
            return true;

        return Contains(person.FirstName, term) ||
               Contains(person.MiddleName, term) ||
               Contains(person.LastName, term) ||
               Contains(person.DisplayName, term) ||
               (!person.HideEmail && Contains(person.Email, term)) ||
               Contains(person.Occupation, term) ||
               Contains(person.Education, term) ||
               Contains(person.Biography, term) ||
               Contains(person.Family?.FamilyName, term) ||
               (!person.HideAddress && person.Locations.Any(location => Contains(location.LocationName, term) ||
                                                 Contains(location.City, term) ||
                                                 Contains(location.State, term) ||
                                                 Contains(location.Country, term) ||
                                                 Contains(location.Village, term))) ||
               (!person.HideDocuments && person.Documents.Any(document => Contains(document.DocumentName, term) ||
                                                                                             Contains(document.DocumentType, term) ||
                                                                                             Contains(document.Description, term))) ||
               person.RelationshipsAsSource.Concat(person.RelationshipsAsTarget)
                   .Any(relationship => !relationship.IsDeleted &&
                       visiblePersonIds.Contains(relationship.PersonId == person.Id
                           ? relationship.RelatedPersonId
                           : relationship.PersonId) &&
                       Contains(relationship.RelationshipType.ToString(), term)) ||
               events.Where(eventItem => eventItem.PersonId == person.Id || eventItem.FamilyId == person.FamilyId)
                   .Any(eventItem => Contains(eventItem.Title, term) ||
                                     Contains(eventItem.Description, term) ||
                                     Contains(eventItem.EventType.ToString(), term));
    }

    private static bool Contains(string? value, string term) =>
        value?.Contains(term, StringComparison.OrdinalIgnoreCase) == true;

    private static bool CanViewPerson(PersonVisibility visibility, FamilyAccessLevel accessLevel) =>
        visibility switch
        {
            PersonVisibility.Public => true,
            PersonVisibility.FamilyOnly => accessLevel <= FamilyAccessLevel.Viewer,
            PersonVisibility.Restricted => accessLevel <= FamilyAccessLevel.Editor,
            PersonVisibility.Private => accessLevel <= FamilyAccessLevel.FamilyAdmin,
            _ => false
        };

    private static Dictionary<Guid, int> CalculateGenerations(IReadOnlyCollection<Person> people, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var peopleIds = people.Select(person => person.Id).ToHashSet();
        var childrenByParent = new Dictionary<Guid, List<Guid>>();
        var childrenWithParents = new HashSet<Guid>();

        foreach (var relationship in people.SelectMany(person => person.RelationshipsAsSource))
        {
            if (!peopleIds.Contains(relationship.PersonId) || !peopleIds.Contains(relationship.RelatedPersonId))
                continue;

            Guid parentId;
            Guid childId;
            if (relationship.Category != RelationshipCategory.ParentChild)
                continue;

            parentId = relationship.PersonId;
            childId = relationship.RelatedPersonId;

            if (!childrenByParent.TryGetValue(parentId, out var children))
            {
                children = new List<Guid>();
                childrenByParent[parentId] = children;
            }
            children.Add(childId);
            childrenWithParents.Add(childId);
        }

        var generations = peopleIds.ToDictionary(id => id, _ => 0);
        var queue = new Queue<Guid>(peopleIds.Where(id => !childrenWithParents.Contains(id)));
        var visited = new HashSet<Guid>(queue);
        while (queue.Count > 0)
        {
            var parentId = queue.Dequeue();
            if (!childrenByParent.TryGetValue(parentId, out var children))
                continue;

            foreach (var childId in children.Distinct())
            {
                generations[childId] = generations[parentId] + 1;
                if (visited.Add(childId))
                    queue.Enqueue(childId);
            }
        }

        return generations;
    }
}
