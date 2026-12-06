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

    [HttpGet("family/{familyId:guid}/pdf")]
    public async Task<IActionResult> FamilyPdf(Guid familyId, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return Unauthorized();

        var access = await _familyAccess.GetAccessLevelAsync(familyId, userId, cancellationToken);
        if (!access.HasValue) return NotFound();

        var preferredLanguage = await _dbContext.Users.AsNoTracking()
            .Where(user => user.Id == userId)
            .Select(user => user.PreferredLanguage)
            .FirstOrDefaultAsync(cancellationToken);
        var language = preferredLanguage is "ta" or "hi" ? preferredLanguage : "en";
        var locale = language == "ta" ? "ta-IN" : language == "hi" ? "hi-IN" : "en-GB";
        var labels = ReportLabelSet.For(language);

        var family = await _dbContext.Families.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == familyId, cancellationToken);
        if (family == null) return NotFound();

        var people = await _dbContext.Persons.AsNoTracking()
            .Where(person => person.FamilyId == familyId)
            .OrderBy(person => person.LastName)
            .ThenBy(person => person.FirstName)
            .Select(person => new PersonReportRow(
                person.FirstName,
                person.MiddleName,
                person.LastName,
                person.DateOfBirth,
                person.DateOfDeath,
                person.IsDeceased,
                person.Visibility,
                person.HideDateOfBirth,
                person.HideProfile))
            .ToListAsync(cancellationToken);

        var visiblePeople = people.Where(person => CanSee(person.Visibility, access.Value) && !person.HideProfile).ToList();
        QuestPDF.Settings.License = LicenseType.Community;

        var bytes = Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(36);
                page.DefaultTextStyle(style => style.FontSize(10));
                page.Header().Column(header =>
                {
                    header.Item().Text(family.FamilyName).FontSize(22).Bold();
                    header.Item().Text(labels.ReportTitle).FontSize(12).FontColor(Colors.Grey.Darken1);
                    header.Item().Text($"{labels.Generated} {DateTime.UtcNow.ToString("g", System.Globalization.CultureInfo.GetCultureInfo(locale))} UTC").FontSize(8);
                });
                page.Content().PaddingVertical(16).Column(column =>
                {
                    column.Spacing(8);
                    column.Item().Text($"{labels.MembersIncluded}: {visiblePeople.Count}").Bold();
                    foreach (var person in visiblePeople)
                    {
                        var name = string.Join(" ", new[] { person.FirstName, person.MiddleName, person.LastName }
                            .Where(value => !string.IsNullOrWhiteSpace(value)));
                        var dates = person.HideDateOfBirth
                            ? "Dates hidden"
                            : $"{person.DateOfBirth?.ToString("yyyy-MM-dd") ?? "Unknown"} – {(person.IsDeceased ? person.DateOfDeath?.ToString("yyyy-MM-dd") ?? "Unknown" : "Living")}";
                        column.Item().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).PaddingVertical(4)
                            .Column(item =>
                            {
                                item.Item().Text(name).SemiBold();
                                item.Item().Text(dates).FontSize(8).FontColor(Colors.Grey.Darken1);
                            });
                    }
                });
                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span($"{labels.Page} ");
                    text.CurrentPageNumber();
                });
            });
        }).GeneratePdf();

        var safeName = string.Concat(family.FamilyName.Where(char.IsLetterOrDigit)).ToLowerInvariant();
        return File(bytes, "application/pdf", $"{(string.IsNullOrEmpty(safeName) ? "family" : safeName)}-report.pdf");
    }

    private sealed record ReportLabelSet(string ReportTitle, string Generated, string MembersIncluded, string DatesHidden, string Unknown, string Living, string Page)
    {
        public static ReportLabelSet For(string language) => language switch
        {
            "ta" => new("குடும்ப மர அறிக்கை", "உருவாக்கப்பட்டது", "சேர்க்கப்பட்ட உறுப்பினர்கள்", "தேதிகள் மறைக்கப்பட்டுள்ளன", "தெரியவில்லை", "உயிருடன்", "பக்கம்"),
            "hi" => new("पारिवारिक वंश-वृक्ष रिपोर्ट", "बनाया गया", "शामिल सदस्य", "तिथियाँ छिपाई गई हैं", "अज्ञात", "जीवित", "पृष्ठ"),
            _ => new("Family tree report", "Generated", "Members included", "Dates hidden", "Unknown", "Living", "Page")
        };
    }

    private static bool CanSee(PersonVisibility visibility, FamilyAccessLevel access) =>
        visibility switch
        {
            PersonVisibility.Public => true,
            PersonVisibility.FamilyOnly => access <= FamilyAccessLevel.Viewer,
            PersonVisibility.Restricted => access <= FamilyAccessLevel.Editor,
            PersonVisibility.Private => access <= FamilyAccessLevel.FamilyAdmin,
            _ => false
        };

    private sealed record PersonReportRow(
        string FirstName,
        string? MiddleName,
        string LastName,
        DateTime? DateOfBirth,
        DateTime? DateOfDeath,
        bool IsDeceased,
        PersonVisibility Visibility,
        bool HideDateOfBirth,
        bool HideProfile);
}
