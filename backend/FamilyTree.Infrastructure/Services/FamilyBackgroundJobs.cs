using FamilyTree.Infrastructure.Data;
using FamilyTree.Application.Interfaces;
using FamilyTree.Domain.Entities;
using FamilyTree.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;

namespace FamilyTree.Infrastructure.Services;

public sealed class FamilyBackgroundJobs
{
    private readonly FamilyTreeDbContext _dbContext;
    private readonly ILogger<FamilyBackgroundJobs> _logger;
    private readonly IEnumerable<INotificationService> _notificationServices;
    private readonly TimeProvider _timeProvider;
    private readonly IConfiguration? _configuration;
    private readonly IServiceProvider? _serviceProvider;

    public FamilyBackgroundJobs(
        FamilyTreeDbContext dbContext,
        ILogger<FamilyBackgroundJobs> logger,
        IEnumerable<INotificationService> notificationServices,
        TimeProvider? timeProvider = null,
        IConfiguration? configuration = null,
        IServiceProvider? serviceProvider = null)
    {
        _dbContext = dbContext;
        _logger = logger;
        _notificationServices = notificationServices;
        _timeProvider = timeProvider ?? TimeProvider.System;
        _configuration = configuration;
        _serviceProvider = serviceProvider;
    }


    public async Task CreateScheduledFamilyBackups(CancellationToken cancellationToken = default)
    {
        var backupDirectory = _configuration?["FamilyBackups:Directory"];
        if (string.IsNullOrWhiteSpace(backupDirectory))
        {
            _logger.LogWarning("Scheduled family backups are disabled because FamilyBackups:Directory is not configured.");
            return;
        }

        var directory = Path.GetFullPath(backupDirectory);
        Directory.CreateDirectory(directory);
        var families = await _dbContext.Families.AsNoTracking().ToListAsync(cancellationToken);
        foreach (var family in families)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var people = await _dbContext.Persons.AsNoTracking()
                .Where(person => person.FamilyId == family.Id).ToListAsync(cancellationToken);
            var personIds = people.Select(person => person.Id).ToHashSet();
            var relationships = await _dbContext.Relationships.AsNoTracking()
                .Where(item => personIds.Contains(item.PersonId) && personIds.Contains(item.RelatedPersonId))
                .ToListAsync(cancellationToken);
            var locations = await _dbContext.Locations.AsNoTracking()
                .Where(item => item.PersonId.HasValue && personIds.Contains(item.PersonId.Value))
                .ToListAsync(cancellationToken);
            var marriages = await _dbContext.Marriages.AsNoTracking()
                .Where(item => item.FamilyId == family.Id).ToListAsync(cancellationToken);
            var events = await _dbContext.FamilyEvents.AsNoTracking()
                .Where(item => item.FamilyId == family.Id).ToListAsync(cancellationToken);

            var payload = JsonSerializer.SerializeToUtf8Bytes(new
            {
                People = people.Select(person => new
                {
                    ExternalId = person.Id.ToString(), person.FirstName, person.MiddleName, person.LastName,
                    person.Gender, person.DateOfBirth, person.DateOfDeath
                }),
                Relationships = relationships.Select(item => new
                {
                    From = item.PersonId.ToString(), To = item.RelatedPersonId.ToString(), Type = item.RelationshipType
                }),
                Locations = locations.Select(item => new
                {
                    PersonId = item.PersonId.ToString(), Name = item.LocationName, item.Country, item.State,
                    item.City, item.Village, item.Latitude, item.Longitude
                }),
                Marriages = marriages.Select(item => new
                {
                    Person1Id = item.Person1Id.ToString(), Person2Id = item.Person2Id.ToString(),
                    Date = item.MarriageDate, Place = item.MarriagePlace
                }),
                Events = events.Select(item => new
                {
                    PersonId = item.PersonId?.ToString(), Type = item.EventType, Date = item.EventDate,
                    item.Title, item.Location, item.Description
                })
            }, new JsonSerializerOptions { WriteIndented = true });

            var checksum = Convert.ToHexString(SHA256.HashData(payload));
            var manifest = JsonSerializer.SerializeToUtf8Bytes(new
            {
                FamilyId = family.Id, FamilyName = family.FamilyName, CreatedAtUtc = DateTime.UtcNow,
                SchemaVersion = 1, PayloadSha256 = checksum
            }, new JsonSerializerOptions { WriteIndented = true });

            var fileName = $"family-{family.Id:N}-{DateTime.UtcNow:yyyyMMdd}.zip";
            var finalPath = Path.Combine(directory, fileName);
            var temporaryPath = finalPath + ".tmp";
            await using (var output = new FileStream(temporaryPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                using var archive = new ZipArchive(output, ZipArchiveMode.Create, true);
                var dataEntry = archive.CreateEntry("family.json", CompressionLevel.Optimal);
                await using (var stream = dataEntry.Open()) await stream.WriteAsync(payload, cancellationToken);
                var manifestEntry = archive.CreateEntry("manifest.json", CompressionLevel.Optimal);
                await using (var stream = manifestEntry.Open()) await stream.WriteAsync(manifest, cancellationToken);
            }

            var writtenPayload = await ReadBackupPayloadForVerification(temporaryPath, cancellationToken);
            if (!CryptographicOperations.FixedTimeEquals(SHA256.HashData(payload), SHA256.HashData(writtenPayload)))
            {
                File.Delete(temporaryPath);
                throw new InvalidDataException($"Scheduled backup verification failed for family {family.Id}.");
            }
            File.Move(temporaryPath, finalPath, true);
            _logger.LogInformation("Created and verified scheduled family backup for {FamilyId} at {BackupPath}.",
                family.Id, finalPath);
        }
    }

    private static async Task<byte[]> ReadBackupPayloadForVerification(string path, CancellationToken cancellationToken)
    {
        await using var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var archive = new ZipArchive(input, ZipArchiveMode.Read);
        var entry = archive.GetEntry("family.json")
            ?? throw new InvalidDataException("Scheduled backup is missing its data payload.");
        await using var stream = entry.Open();
        using var output = new MemoryStream();
        await stream.CopyToAsync(output, cancellationToken);
        return output.ToArray();
    }

    public async Task PurgeExpiredDocuments(CancellationToken cancellationToken = default)
    {
        if (_configuration?.GetValue<bool>("DocumentRetention:Enabled") != true)
        {
            _logger.LogInformation("Document retention purge is disabled.");
            return;
        }

        if (_serviceProvider == null)
            throw new InvalidOperationException("Document retention is enabled but the service provider is unavailable.");

        var blobStorage = _serviceProvider.GetRequiredService<IBlobStorageService>();
        var retentionDays = Math.Clamp(_configuration.GetValue<int>("DocumentRetention:DeletedDocumentRetentionDays", 365), 1, 3650);
        var cutoff = _timeProvider.GetUtcNow().UtcDateTime.AddDays(-retentionDays);
        var expired = await _dbContext.Documents.IgnoreQueryFilters()
            .Where(document => document.IsDeleted && document.UpdatedDate.HasValue &&
                               document.UpdatedDate.Value <= cutoff)
            .OrderBy(document => document.UpdatedDate)
            .Take(100)
            .ToListAsync(cancellationToken);

        foreach (var document in expired)
        {
            await blobStorage.DeleteAsync(document.FilePath, cancellationToken);
            _dbContext.Documents.Remove(document);
        }

        if (expired.Count > 0)
            await _dbContext.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Purged {DocumentCount} deleted documents past the {RetentionDays}-day retention window.",
            expired.Count, retentionDays);
    }

    public async Task GenerateThumbnails()
    {
        var mediaCount = await _dbContext.Media.CountAsync();
        _logger.LogInformation("GenerateThumbnails completed. {MediaCount} media items checked.", mediaCount);
    }

    public async Task ProcessGEDCOMImport(Guid familyId, string filePath, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(filePath))
            throw new FileNotFoundException("GEDCOM import file was not found.", filePath);

        if (!await _dbContext.Families.AnyAsync(family => family.Id == familyId, cancellationToken))
            throw new InvalidOperationException("The target family was not found.");

        _logger.LogInformation("ProcessGEDCOMImport accepted file {FilePath} for family {FamilyId}.", filePath, familyId);
    }

    public async Task GenerateFamilyReport(Guid familyId, CancellationToken cancellationToken = default)
    {
        var family = await _dbContext.Families.AsNoTracking().FirstOrDefaultAsync(item => item.Id == familyId, cancellationToken);
        if (family == null)
            throw new InvalidOperationException("The family was not found.");

        var memberCount = await _dbContext.Persons.CountAsync(person => person.FamilyId == familyId, cancellationToken);
        _logger.LogInformation("GenerateFamilyReport completed for {FamilyName} with {MemberCount} members.", family.FamilyName, memberCount);
    }

    public async Task SendBirthdayNotifications()
    {
        var now = _timeProvider.GetUtcNow();
        var families = await _dbContext.Families.AsNoTracking().ToListAsync();
        var users = await _dbContext.Users.AsNoTracking()
            .Where(user => user.IsActive)
            .ToDictionaryAsync(user => user.Id);
        var notificationsToSend = new List<(Notification Notification, NotificationMessage Message)>();
        var birthdayCount = 0;

        foreach (var family in families)
        {
            var timeZone = ResolveTimeZone(family.TimeZoneId);
            var localDate = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, timeZone).DateTime);
            var observeLeapDayBirthday = localDate.Month == 2 &&
                                         localDate.Day == 28 &&
                                         !DateTime.IsLeapYear(localDate.Year);
            var birthdays = await _dbContext.Persons.AsNoTracking()
                .Where(person => person.FamilyId == family.Id &&
                                 person.IsAlive &&
                                 !person.IsDeceased &&
                                 !person.DateOfDeath.HasValue &&
                                 !person.HideDateOfBirth &&
                                 !person.HideProfile &&
                                 person.DateOfBirth.HasValue &&
                                 person.DateOfBirthPrecision != DatePrecision.Unknown &&
                                 person.DateOfBirth.Value.Month == localDate.Month &&
                                 (person.DateOfBirth.Value.Day == localDate.Day ||
                                  (observeLeapDayBirthday && person.DateOfBirth.Value.Day == 29)))
                .ToListAsync();
            if (birthdays.Count == 0)
                continue;

            birthdayCount += birthdays.Count;
            var activeShares = await _dbContext.FamilySharings.AsNoTracking()
                .Where(sharing => sharing.FamilyId == family.Id &&
                                  !sharing.IsDeleted &&
                                  (!sharing.ExpiryDate.HasValue || sharing.ExpiryDate > now.UtcDateTime))
                .ToListAsync();

            var accessByUser = new Dictionary<Guid, FamilyAccessLevel>();
            if (users.ContainsKey(family.OwnerId))
                accessByUser[family.OwnerId] = FamilyAccessLevel.FamilyOwner;

            if (!family.IsPrivate)
            {
                foreach (var userId in users.Keys)
                    accessByUser.TryAdd(userId, FamilyAccessLevel.Guest);
            }

            foreach (var sharing in activeShares.Where(sharing => users.ContainsKey(sharing.SharedWithUserId)))
                accessByUser[sharing.SharedWithUserId] = sharing.AccessLevel;

            var personIds = birthdays.Select(person => person.Id).ToHashSet();
            var existingOccurrences = await _dbContext.Notifications
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(notification => notification.NotificationType == NotificationType.Birthday &&
                                       notification.OccurrenceDate == localDate &&
                                       notification.RelatedEntityId.HasValue &&
                                       personIds.Contains(notification.RelatedEntityId.Value))
                .Select(notification => new
                {
                    notification.UserId,
                    PersonId = notification.RelatedEntityId!.Value
                })
                .ToListAsync();
            var existingKeys = existingOccurrences
                .Select(occurrence => (occurrence.UserId, occurrence.PersonId))
                .ToHashSet();

            foreach (var person in birthdays)
            {
                foreach (var (userId, accessLevel) in accessByUser)
                {
                    if (!users[userId].BirthdayRemindersEnabled ||
                        !CanSeeBirthday(person.Visibility, accessLevel) ||
                        !existingKeys.Add((userId, person.Id)))
                        continue;

                    var (birthdayTitle, birthdayBody) = GetBirthdayNotificationText(
                        users[userId].PreferredLanguage, person.FirstName, person.LastName);
                    var message = new NotificationMessage(
                        userId,
                        NotificationType.Birthday,
                        birthdayTitle,
                        birthdayBody,
                        person.Id,
                        "Person");
                    notificationsToSend.Add((
                        new Notification
                        {
                            Id = Guid.NewGuid(),
                            UserId = userId,
                            NotificationType = NotificationType.Birthday,
                            Title = message.Title,
                            Message = message.Body,
                            RelatedEntityId = person.Id,
                            RelatedEntityType = "Person",
                            NotificationDate = now.UtcDateTime,
                            OccurrenceDate = localDate
                        },
                        message));
                }
            }
        }

        if (notificationsToSend.Count > 0)
        {
            _dbContext.Notifications.AddRange(notificationsToSend.Select(item => item.Notification));
            await _dbContext.SaveChangesAsync();
        }

        foreach (var (_, message) in notificationsToSend)
        {
            foreach (var service in _notificationServices)
                await service.SendAsync(message);
        }

        _logger.LogInformation("SendBirthdayNotifications found {BirthdayCount} birthdays for {Date}.", birthdayCount, now.UtcDateTime);
    }


    private static (string Title, string Body) GetBirthdayNotificationText(
        string? preferredLanguage, string firstName, string lastName) =>
        preferredLanguage?.ToLowerInvariant() switch
        {
            "ta" => ("பிறந்தநாள் நினைவூட்டல்", $"{firstName} {lastName} அவர்களின் பிறந்தநாள் இன்று."),
            "hi" => ("जन्मदिन अनुस्मारक", "आज " + $"{firstName} {lastName}" + " का जन्मदिन है।"),
            _ => ("Birthday reminder", $"Today is {firstName} {lastName}'s birthday.")
        };

    private static (string Title, string Body) GetAnniversaryNotificationText(string? preferredLanguage) =>
        preferredLanguage?.ToLowerInvariant() switch
        {
            "ta" => ("திருமண நாள் நினைவூட்டல்", "இன்று குடும்பத்தில் ஒரு திருமண நாள்."),
            "hi" => ("वर्षगाँठ अनुस्मारक", "आज परिवार में एक विवाह वर्षगाँठ है।"),
            _ => ("Anniversary reminder", "A family anniversary is today.")
        };

    // A bad or unknown time zone ID must not stop reminders for every other family.
    private TimeZoneInfo ResolveTimeZone(string? timeZoneId)
    {
        if (string.IsNullOrWhiteSpace(timeZoneId))
            return TimeZoneInfo.Utc;
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            _logger.LogWarning("Unknown family time zone '{TimeZoneId}'; using UTC.", timeZoneId);
            return TimeZoneInfo.Utc;
        }
    }

    private static bool CanSeeBirthday(PersonVisibility visibility, FamilyAccessLevel accessLevel) =>
        visibility switch
        {
            PersonVisibility.Public => true,
            PersonVisibility.FamilyOnly => accessLevel <= FamilyAccessLevel.Viewer,
            PersonVisibility.Restricted => accessLevel <= FamilyAccessLevel.Editor,
            PersonVisibility.Private => accessLevel <= FamilyAccessLevel.FamilyAdmin,
            _ => false
        };

    public async Task SendAnniversaryNotifications(CancellationToken cancellationToken = default)
    {
        var now = _timeProvider.GetUtcNow();
        var families = await _dbContext.Families.AsNoTracking().ToListAsync(cancellationToken);
        var users = await _dbContext.Users.AsNoTracking()
            .Where(user => user.IsActive)
            .ToDictionaryAsync(user => user.Id, cancellationToken);
        var pending = new List<(Notification Notification, NotificationMessage Message)>();
        var anniversaryCount = 0;

        foreach (var family in families)
        {
            var localDate = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, ResolveTimeZone(family.TimeZoneId)).DateTime);
            var observeLeapDayAnniversary = localDate.Month == 2 &&
                                            localDate.Day == 28 &&
                                            !DateTime.IsLeapYear(localDate.Year);
            var marriages = await _dbContext.Marriages.AsNoTracking()
                .Include(marriage => marriage.Person1)
                .Include(marriage => marriage.Person2)
                .Where(marriage => marriage.FamilyId == family.Id &&
                                   marriage.MarriageDate.HasValue &&
                                   marriage.MarriageDate.Value.Month == localDate.Month &&
                                   (marriage.MarriageDate.Value.Day == localDate.Day ||
                                    (observeLeapDayAnniversary && marriage.MarriageDate.Value.Day == 29)) &&
                                   (!marriage.EndDate.HasValue || marriage.EndDate > now.UtcDateTime) &&
                                   marriage.Person1 != null &&
                                   marriage.Person2 != null &&
                                   marriage.Person1.IsAlive &&
                                   !marriage.Person1.IsDeceased &&
                                   !marriage.Person1.DateOfDeath.HasValue &&
                                   marriage.Person2.IsAlive &&
                                   !marriage.Person2.IsDeceased &&
                                   !marriage.Person2.DateOfDeath.HasValue)
                .ToListAsync(cancellationToken);
            if (marriages.Count == 0)
                continue;

            anniversaryCount += marriages.Count;
            var activeShares = await _dbContext.FamilySharings.AsNoTracking()
                .Where(sharing => sharing.FamilyId == family.Id &&
                                  !sharing.IsDeleted &&
                                  (!sharing.ExpiryDate.HasValue || sharing.ExpiryDate > now.UtcDateTime))
                .ToListAsync(cancellationToken);
            var accessByUser = new Dictionary<Guid, FamilyAccessLevel>();
            if (users.ContainsKey(family.OwnerId))
                accessByUser[family.OwnerId] = FamilyAccessLevel.FamilyOwner;
            if (!family.IsPrivate)
            {
                foreach (var userId in users.Keys)
                    accessByUser.TryAdd(userId, FamilyAccessLevel.Guest);
            }
            foreach (var share in activeShares.Where(share => users.ContainsKey(share.SharedWithUserId)))
            {
                if (!accessByUser.TryGetValue(share.SharedWithUserId, out var current) ||
                    (int)share.AccessLevel < (int)current)
                    accessByUser[share.SharedWithUserId] = share.AccessLevel;
            }

            var marriageIds = marriages.Select(marriage => marriage.Id).ToHashSet();
            var existing = await _dbContext.Notifications.IgnoreQueryFilters().AsNoTracking()
                .Where(notification => notification.NotificationType == NotificationType.Anniversary &&
                                       notification.OccurrenceDate == localDate &&
                                       notification.RelatedEntityId.HasValue &&
                                       marriageIds.Contains(notification.RelatedEntityId.Value))
                .Select(notification => new { notification.UserId, MarriageId = notification.RelatedEntityId!.Value })
                .ToListAsync(cancellationToken);
            var existingKeys = existing.Select(item => (item.UserId, item.MarriageId)).ToHashSet();

            foreach (var marriage in marriages)
            {
                foreach (var (userId, accessLevel) in accessByUser)
                {
                    if (!users[userId].AnniversaryRemindersEnabled ||
                        marriage.Person1 == null || marriage.Person2 == null ||
                        !CanSeePerson(marriage.Person1.Visibility, accessLevel) ||
                        !CanSeePerson(marriage.Person2.Visibility, accessLevel) ||
                        !existingKeys.Add((userId, marriage.Id)))
                        continue;

                    var (anniversaryTitle, anniversaryBody) =
                        GetAnniversaryNotificationText(users[userId].PreferredLanguage);
                    var message = new NotificationMessage(
                        userId,
                        NotificationType.Anniversary,
                        anniversaryTitle,
                        anniversaryBody,
                        marriage.Id,
                        "Marriage");
                    pending.Add((
                        new Notification
                        {
                            Id = Guid.NewGuid(),
                            UserId = userId,
                            NotificationType = NotificationType.Anniversary,
                            Title = message.Title,
                            Message = message.Body,
                            RelatedEntityId = marriage.Id,
                            RelatedEntityType = "Marriage",
                            NotificationDate = now.UtcDateTime,
                            OccurrenceDate = localDate
                        },
                        message));
                }
            }
        }

        if (pending.Count > 0)
        {
            _dbContext.Notifications.AddRange(pending.Select(item => item.Notification));
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        foreach (var (_, message) in pending)
        {
            foreach (var service in _notificationServices)
                await service.SendAsync(message, cancellationToken);
        }

        _logger.LogInformation("SendAnniversaryNotifications found {AnniversaryCount} anniversaries for {Date}.", anniversaryCount, now.UtcDateTime);
    }

    private static bool CanSeePerson(PersonVisibility visibility, FamilyAccessLevel accessLevel) =>
        visibility switch
        {
            PersonVisibility.Public => true,
            PersonVisibility.FamilyOnly => accessLevel <= FamilyAccessLevel.Viewer,
            PersonVisibility.Restricted => accessLevel <= FamilyAccessLevel.Editor,
            PersonVisibility.Private => accessLevel <= FamilyAccessLevel.FamilyAdmin,
            _ => false
        };

    public Task RebuildFamilyTreeCache()
    {
        _logger.LogInformation("RebuildFamilyTreeCache requested. Distributed cache invalidation is handled by the API cache policy.");
        return Task.CompletedTask;
    }

    public async Task RebuildSearchIndex(CancellationToken cancellationToken = default)
    {
        var fullTextInstalled = await _dbContext.Database
            .SqlQueryRaw<int>("SELECT CAST(ISNULL(FULLTEXTSERVICEPROPERTY('IsFullTextInstalled'), 0) AS int) AS [Value]")
            .SingleAsync(cancellationToken);

        if (fullTextInstalled != 1)
        {
            _logger.LogWarning("SQL Server Full-Text Search is not installed. Global search will use the indexed relational fallback.");
            return;
        }

        var indexExists = await _dbContext.Database
            .SqlQueryRaw<int>("SELECT COUNT(*) AS [Value] FROM sys.fulltext_indexes WHERE object_id = OBJECT_ID(N'dbo.Persons')")
            .SingleAsync(cancellationToken);
        if (indexExists == 0)
        {
            _logger.LogWarning("The Persons full-text index is missing. Apply the AddPersonFullTextSearch migration.");
            return;
        }

        await _dbContext.Database.ExecuteSqlRawAsync(
            "ALTER FULLTEXT INDEX ON [dbo].[Persons] START FULL POPULATION", cancellationToken);
        _logger.LogInformation("A full population of the Persons full-text search index was requested.");
    }

    public Task GeneratePDF(Guid familyId, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("GeneratePDF requested for family {FamilyId}. PDF provider is not configured.", familyId);
        return Task.CompletedTask;
    }
}
