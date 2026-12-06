using System.Security.Claims;
using Asp.Versioning;
using FamilyTree.API.Services;
using FamilyTree.Application.Interfaces;
using FamilyTree.Domain.Enums;
using FamilyTree.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace FamilyTree.API.Controllers;

[Route("api/v{version:apiVersion}/reports")]
[ApiController]
[ApiVersion("1.0")]
[Authorize]
[ServiceFilter(typeof(FamilyAccessFilter))]
public sealed class ReportsController : ControllerBase
{
    private readonly FamilyTreeDbContext _dbContext;
    private readonly IFamilyAccessService _familyAccess;

    public ReportsController(FamilyTreeDbContext dbContext, IFamilyAccessService familyAccess)
    {
        _dbContext = dbContext;
        _familyAccess = familyAccess;
    }

    [HttpGet("family/{familyId:guid}/statistics")]
    public async Task<IActionResult> FamilyStatistics(Guid familyId, CancellationToken cancellationToken)
    {
        var report = await LoadReportDataAsync(familyId, cancellationToken);
        if (report == null) return NotFound();
        var people = report.People;
        var knownAges = people.Where(person => !person.HideDateOfBirth && !person.HideProfile)
            .Select(person => PersonAge(person.DateOfBirth, person.IsDeceased || person.DateOfDeath.HasValue ? person.DateOfDeath : DateTime.UtcNow))
            .Where(age => age.HasValue).Select(age => age!.Value).ToList();
        return Ok(new
        {
            familyId,
            totalMembers = people.Count,
            livingMembers = people.Count(person => !person.IsDeceased && !person.DateOfDeath.HasValue),
            deceasedMembers = people.Count(person => person.IsDeceased || person.DateOfDeath.HasValue),
            maleMembers = people.Count(person => person.Gender == Gender.Male),
            femaleMembers = people.Count(person => person.Gender == Gender.Female),
            otherOrUnknownGender = people.Count(person => person.Gender is not (Gender.Male or Gender.Female)),
            averageRecordedAge = knownAges.Count == 0 ? (double?)null : Math.Round(knownAges.Average(), 1),
            oldestRecordedAge = knownAges.Count == 0 ? (int?)null : knownAges.Max(),
            marriages = report.MarriageCount,
            historicalEvents = report.Events.Count,
            recordedLocations = report.LocationCount,
            generations = report.Generations.Count,
            earliestBirthYear = people.Where(person => !person.HideDateOfBirth && person.DateOfBirth.HasValue)
                .Select(person => (int?)person.DateOfBirth!.Value.Year).Min(),
            latestBirthYear = people.Where(person => !person.HideDateOfBirth && person.DateOfBirth.HasValue)
                .Select(person => (int?)person.DateOfBirth!.Value.Year).Max()
        });
    }

    [HttpGet("family/{familyId:guid}/generations")]
    public async Task<IActionResult> FamilyGenerations(Guid familyId, CancellationToken cancellationToken)
    {
        var report = await LoadReportDataAsync(familyId, cancellationToken);
        if (report == null) return NotFound();
        return Ok(new
        {
            familyId,
            generationCount = report.Generations.Count,
            generations = report.Generations.Select((members, index) => new
            {
                generation = index + 1,
                memberCount = members.Count,
                members = members.Select(person => new
                {
                    person.Id,
                    name = person.Name,
                    birthYear = person.HideDateOfBirth ? null : person.DateOfBirth?.Year,
                    deceased = person.IsDeceased || person.DateOfDeath.HasValue
                })
            })
        });
    }

    [HttpGet("family/{familyId:guid}/pdf")]
    public async Task<IActionResult> FamilyPdf(Guid familyId, [FromQuery] string? language, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return Unauthorized();
        var access = await _familyAccess.GetAccessLevelAsync(familyId, userId, cancellationToken);
        if (!access.HasValue) return NotFound();

        var preferredLanguage = await _dbContext.Users.AsNoTracking()
            .Where(user => user.Id == userId).Select(user => user.PreferredLanguage)
            .FirstOrDefaultAsync(cancellationToken);
        var selectedLanguage = (language ?? preferredLanguage ?? "en").ToLowerInvariant();
        var normalizedLanguage = selectedLanguage is "ta" or "hi" ? selectedLanguage : "en";
        var labels = ReportLabelSet.For(normalizedLanguage);
        var report = await LoadReportDataAsync(familyId, cancellationToken, access.Value);
        if (report == null) return NotFound();

        QuestPDF.Settings.License = LicenseType.Community;
        var now = DateTime.UtcNow;
        var visible = report.People;
        var living = visible.Count(person => !person.IsDeceased && !person.DateOfDeath.HasValue);
        var deceased = visible.Count - living;
        var bytes = Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(34);
                page.DefaultTextStyle(style => style.FontSize(9));
                page.Header().Column(header =>
                {
                    header.Item().Text(report.FamilyName).FontSize(22).Bold();
                    header.Item().Text(labels.ReportTitle).FontSize(13).FontColor(Colors.Grey.Darken1);
                    header.Item().Text($"{labels.Generated}: {now.ToString("g", labels.Culture)} UTC").FontSize(8);
                });
                page.Content().PaddingVertical(14).Column(column =>
                {
                    column.Spacing(10);
                    column.Item().Text(labels.Statistics).FontSize(14).Bold();
                    column.Item().Text($"{labels.Members}: {visible.Count}    {labels.Living}: {living}    {labels.Deceased}: {deceased}");
                    column.Item().Text($"{labels.Marriages}: {report.MarriageCount}    {labels.Events}: {report.Events.Count}    {labels.Locations}: {report.LocationCount}");
                    column.Item().Text($"{labels.Generations}: {report.Generations.Count}").Bold();

                    column.Item().PaddingTop(8).Text(labels.GenerationReport).FontSize(14).Bold();
                    foreach (var generation in report.Generations.Select((members, index) => (members, index)))
                    {
                        column.Item().Text($"{labels.Generation} {generation.index + 1} ({generation.members.Count})").SemiBold();
                        column.Item().Text(string.Join(", ", generation.members.Select(person =>
                            person.HideDateOfBirth || !person.DateOfBirth.HasValue
                                ? person.Name
                                : $"{person.Name} ({person.DateOfBirth.Value.Year})")));
                    }

                    column.Item().PaddingTop(8).Text(labels.History).FontSize(14).Bold();
                    foreach (var person in visible.OrderBy(person => person.DateOfBirth ?? DateTime.MaxValue).ThenBy(person => person.Name))
                    {
                        var dates = person.HideDateOfBirth
                            ? labels.DatesHidden
                            : $"{person.DateOfBirth?.ToString("d", labels.Culture) ?? labels.Unknown} – " +
                              (person.IsDeceased || person.DateOfDeath.HasValue
                                  ? person.DateOfDeath?.ToString("d", labels.Culture) ?? labels.Unknown
                                  : labels.Living);
                        column.Item().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).PaddingVertical(3)
                            .Column(item =>
                            {
                                item.Item().Text(person.Name).SemiBold();
                                item.Item().Text(dates).FontSize(8).FontColor(Colors.Grey.Darken1);
                            });
                    }

                    if (report.Events.Count > 0)
                    {
                        column.Item().PaddingTop(8).Text(labels.EventsHistory).FontSize(14).Bold();
                        foreach (var item in report.Events.OrderBy(item => item.EventDate))
                            column.Item().Text($"{item.EventDate.ToString("d", labels.Culture)} — {item.Title}");
                    }
                });
                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span($"{labels.Page} ");
                    text.CurrentPageNumber();
                });
            });
        }).GeneratePdf();

        var safeName = string.Concat(report.FamilyName.Where(char.IsLetterOrDigit)).ToLowerInvariant();
        return File(bytes, "application/pdf",
            $"{(string.IsNullOrEmpty(safeName) ? "family" : safeName)}-{normalizedLanguage}-history.pdf");
    }

    private async Task<FamilyReportData?> LoadReportDataAsync(
        Guid familyId, CancellationToken cancellationToken, FamilyAccessLevel? accessOverride = null)
    {
        var family = await _dbContext.Families.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == familyId, cancellationToken);
        if (family == null) return null;

        FamilyAccessLevel access;
        if (accessOverride.HasValue) access = accessOverride.Value;
        else
        {
            if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return null;
            var value = await _familyAccess.GetAccessLevelAsync(familyId, userId, cancellationToken);
            if (!value.HasValue) return null;
            access = value.Value;
        }

        var people = await _dbContext.Persons.AsNoTracking().Where(person => person.FamilyId == familyId)
            .Select(person => new ReportPerson(
                person.Id, person.FirstName, person.MiddleName, person.LastName, person.Gender,
                person.DateOfBirth, person.DateOfDeath, person.IsDeceased, person.Visibility,
                person.HideDateOfBirth, person.HideProfile))
            .ToListAsync(cancellationToken);
        var visible = people.Where(person => CanSee(person.Visibility, access) && !person.HideProfile).ToList();
        var ids = visible.Select(person => person.Id).ToHashSet();
        var links = await _dbContext.Relationships.AsNoTracking()
            .Where(link => ids.Contains(link.PersonId) && ids.Contains(link.RelatedPersonId) &&
                           link.Category == RelationshipCategory.ParentChild)
            .Select(link => new ParentChildLink(link.PersonId, link.RelatedPersonId))
            .ToListAsync(cancellationToken);
        var marriages = await _dbContext.Marriages.AsNoTracking()
            .CountAsync(item => item.FamilyId == familyId, cancellationToken);
        var events = await _dbContext.FamilyEvents.AsNoTracking()
            .Where(item => item.FamilyId == familyId &&
                           (!item.PersonId.HasValue || ids.Contains(item.PersonId.Value)))
            .OrderBy(item => item.EventDate)
            .Select(item => new ReportEvent(item.EventDate, item.Title))
            .ToListAsync(cancellationToken);
        var locationCount = await _dbContext.Locations.AsNoTracking()
            .CountAsync(item => item.FamilyId == familyId, cancellationToken);

        return new FamilyReportData(family.FamilyName, visible, BuildGenerations(visible, links), marriages, events, locationCount);
    }

    private static List<List<ReportPerson>> BuildGenerations(List<ReportPerson> people, List<ParentChildLink> links)
    {
        if (people.Count == 0) return new List<List<ReportPerson>>();
        var byId = people.ToDictionary(person => person.Id);
        var children = links.GroupBy(link => link.ParentId)
            .ToDictionary(group => group.Key, group => group.Select(link => link.ChildId).Distinct().ToList());
        var hasParent = links.Select(link => link.ChildId).ToHashSet();
        var levels = new Dictionary<Guid, int>();
        var queue = new Queue<Guid>();
        foreach (var root in people.Where(person => !hasParent.Contains(person.Id)))
        {
            levels[root.Id] = 0;
            queue.Enqueue(root.Id);
        }
        while (queue.Count > 0)
        {
            var parent = queue.Dequeue();
            if (!children.TryGetValue(parent, out var descendants)) continue;
            foreach (var child in descendants)
            {
                if (!byId.ContainsKey(child) || levels.ContainsKey(child)) continue;
                levels[child] = levels[parent] + 1;
                queue.Enqueue(child);
            }
        }
        foreach (var person in people.Where(person => !levels.ContainsKey(person.Id)))
        {
            levels[person.Id] = 0;
            queue.Enqueue(person.Id);
            while (queue.Count > 0)
            {
                var parent = queue.Dequeue();
                if (!children.TryGetValue(parent, out var descendants)) continue;
                foreach (var child in descendants)
                {
                    if (!byId.ContainsKey(child) || levels.ContainsKey(child)) continue;
                    levels[child] = levels[parent] + 1;
                    queue.Enqueue(child);
                }
            }
        }
        return levels.GroupBy(item => item.Value).OrderBy(group => group.Key)
            .Select(group => group.Select(item => byId[item.Key]).OrderBy(person => person.Name).ToList()).ToList();
    }

    private static int? PersonAge(DateTime? birth, DateTime? end)
    {
        if (!birth.HasValue || !end.HasValue || end.Value < birth.Value) return null;
        var age = end.Value.Year - birth.Value.Year;
        if (end.Value.Date < birth.Value.Date.AddYears(age)) age--;
        return age;
    }

    private static bool CanSee(PersonVisibility visibility, FamilyAccessLevel access) => visibility switch
    {
        PersonVisibility.Public => true,
        PersonVisibility.FamilyOnly => access <= FamilyAccessLevel.Viewer,
        PersonVisibility.Restricted => access <= FamilyAccessLevel.Editor,
        PersonVisibility.Private => access <= FamilyAccessLevel.FamilyAdmin,
        _ => false
    };

    private sealed record ReportPerson(
        Guid Id, string FirstName, string? MiddleName, string LastName, Gender Gender,
        DateTime? DateOfBirth, DateTime? DateOfDeath, bool IsDeceased,
        PersonVisibility Visibility, bool HideDateOfBirth, bool HideProfile)
    {
        public string Name => string.Join(" ", new[] { FirstName, MiddleName, LastName }
            .Where(value => !string.IsNullOrWhiteSpace(value)));
    }

    private sealed record ParentChildLink(Guid ParentId, Guid ChildId);
    private sealed record ReportEvent(DateTime EventDate, string Title);
    private sealed record FamilyReportData(
        string FamilyName, List<ReportPerson> People, List<List<ReportPerson>> Generations,
        int MarriageCount, List<ReportEvent> Events, int LocationCount);

    private sealed record ReportLabelSet(
        string ReportTitle, string Generated, string Statistics, string Members, string Living,
        string Deceased, string Marriages, string Events, string Locations, string Generations,
        string GenerationReport, string Generation, string History, string EventsHistory,
        string DatesHidden, string Unknown, string Page, System.Globalization.CultureInfo Culture)
    {
        public static ReportLabelSet For(string language) => language switch
        {
            "ta" => new("குடும்ப வரலாற்று அறிக்கை", "உருவாக்கப்பட்டது", "குடும்ப புள்ளிவிவரங்கள்",
                "உறுப்பினர்கள்", "உயிருடன்", "இறந்தவர்கள்", "திருமணங்கள்", "நிகழ்வுகள்",
                "இடங்கள்", "தலைமுறைகள்", "தலைமுறை வாரியான அறிக்கை", "தலைமுறை",
                "குடும்ப வரலாறு", "வரலாற்று நிகழ்வுகள்", "தேதிகள் மறைக்கப்பட்டுள்ளன",
                "தெரியவில்லை", "பக்கம்", System.Globalization.CultureInfo.GetCultureInfo("ta-IN")),
            "hi" => new("पारिवारिक इतिहास रिपोर्ट", "निर्मित", "परिवार के आँकड़े",
                "सदस्य", "जीवित", "दिवंगत", "विवाह", "घटनाएँ", "स्थान", "पीढ़ियाँ",
                "पीढ़ीवार रिपोर्ट", "पीढ़ी", "पारिवारिक इतिहास", "ऐतिहासिक घटनाएँ",
                "तिथियाँ छिपाई गई हैं", "अज्ञात", "पृष्ठ", System.Globalization.CultureInfo.GetCultureInfo("hi-IN")),
            _ => new("Family history report", "Generated", "Family statistics",
                "Members", "Living", "Deceased", "Marriages", "Events", "Locations",
                "Generations", "Generation-wise report", "Generation", "Family history",
                "Historical events", "Dates hidden", "Unknown", "Page",
                System.Globalization.CultureInfo.GetCultureInfo("en-GB"))
        };
    }
}
