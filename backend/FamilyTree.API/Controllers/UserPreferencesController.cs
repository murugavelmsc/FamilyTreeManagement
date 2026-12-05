using System.Security.Claims;
using Asp.Versioning;
using FamilyTree.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FamilyTree.API.Controllers;

[Route("api/v{version:apiVersion}/user-preferences")]
[ApiController]
[ApiVersion("1.0")]
[Authorize]
public sealed class UserPreferencesController : ControllerBase
{
    private readonly FamilyTreeDbContext _dbContext;
    public UserPreferencesController(FamilyTreeDbContext dbContext) => _dbContext = dbContext;

    [HttpGet("language")]
    public async Task<IActionResult> GetLanguagePreference(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var language = await _dbContext.Users.AsNoTracking()
            .Where(item => item.Id == userId && item.IsActive)
            .Select(item => item.PreferredLanguage)
            .SingleOrDefaultAsync(cancellationToken);
        return language == null ? NotFound() : Ok(new LanguagePreferenceResponse(language));
    }

    [HttpPut("language")]
    public async Task<IActionResult> UpdateLanguagePreference(
        [FromBody] UpdateLanguagePreferenceRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var language = request.Language?.Trim().ToLowerInvariant();
        if (language is not ("en" or "ta" or "hi"))
            return BadRequest(new { message = "Supported languages are en, ta and hi." });

        var user = await _dbContext.Users
            .SingleOrDefaultAsync(item => item.Id == userId && item.IsActive, cancellationToken);
        if (user == null) return NotFound();

        user.PreferredLanguage = language;
        user.UpdatedDate = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpGet("notifications")]
    public async Task<IActionResult> GetNotificationPreferences(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var user = await _dbContext.Users.AsNoTracking()
            .Where(item => item.Id == userId && item.IsActive)
            .Select(item => new NotificationPreferencesResponse(
                item.EmailNotificationsEnabled,
                item.PushNotificationsEnabled,
                item.BirthdayRemindersEnabled,
                item.AnniversaryRemindersEnabled))
            .SingleOrDefaultAsync(cancellationToken);
        return user == null ? NotFound() : Ok(user);
    }

    [HttpPut("notifications")]
    public async Task<IActionResult> UpdateNotificationPreferences(
        [FromBody] UpdateNotificationPreferencesRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var user = await _dbContext.Users
            .SingleOrDefaultAsync(item => item.Id == userId && item.IsActive, cancellationToken);
        if (user == null) return NotFound();

        user.EmailNotificationsEnabled = request.EmailNotificationsEnabled;
        user.PushNotificationsEnabled = request.PushNotificationsEnabled;
        user.BirthdayRemindersEnabled = request.BirthdayRemindersEnabled;
        user.AnniversaryRemindersEnabled = request.AnniversaryRemindersEnabled;
        user.UpdatedDate = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private bool TryGetUserId(out Guid userId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);
}

public sealed record NotificationPreferencesResponse(
    bool EmailNotificationsEnabled,
    bool PushNotificationsEnabled,
    bool BirthdayRemindersEnabled,
    bool AnniversaryRemindersEnabled);

public sealed record UpdateNotificationPreferencesRequest(
    bool EmailNotificationsEnabled,
    bool PushNotificationsEnabled,
    bool BirthdayRemindersEnabled,
    bool AnniversaryRemindersEnabled);

public sealed record LanguagePreferenceResponse(string Language);

public sealed record UpdateLanguagePreferenceRequest(string Language);
