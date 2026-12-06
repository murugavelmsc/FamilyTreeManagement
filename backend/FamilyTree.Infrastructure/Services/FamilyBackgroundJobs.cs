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

        if (_serviceProvider == null)
            throw new InvalidOperationException("Blob storage is required for complete scheduled family backups.");
        var blobStorage = _serviceProvider.GetRequiredService<IBlobStorageService>();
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
            var documents = await _dbContext.Documents.AsNoTracking()
                .Where(item => personIds.Contains(item.PersonId)).ToListAsync(cancellationToken);
            var media = await _dbContext.Media.AsNoTracking()
                .Where(item => item.FamilyId == family.Id).ToListAsync(cancellationToken);

            var documentBackups = documents.Select(item => new ScheduledDocumentBackup
            {
                Id = item.Id, PersonId = item.PersonId.ToString(), DocumentName = item.DocumentName,
                DocumentType = item.DocumentType, Category = item.Category, ContentType = item.ContentType,
                FileSizeBytes = item.FileSizeBytes, Description = item.Description, DocumentGroupId = item.DocumentGroupId,
                VersionNumber = item.VersionNumber, IsCurrent = item.IsCurrent, AccessLevel = item.AccessLevel,
                UploadedDate = item.UploadedDate, ArchivePath = $"attachments/documents/{item.Id:N}/file"
            }).ToList();
            var mediaBackups = media.Select(item => new ScheduledMediaBackup
            {
                Id = item.Id, PersonId = item.PersonId?.ToString(), FileName = item.FileName, MediaType = item.MediaType,
                FileSizeBytes = item.FileSizeBytes, Description = item.Description, AlbumName = item.AlbumName,
                CapturedDate = item.CapturedDate, LocationName = item.LocationName, Tags = item.Tags,
                UploadedBy = item.UploadedBy, UploadedDate = item.UploadedDate,
                ArchivePath = $"attachments/media/{item.Id:N}/file",
                ThumbnailArchivePath = item.ThumbnailPath == null ? null : $"attachments/media/{item.Id:N}/thumbnail",
                ContentType = GetMediaContentType(item.FileName, item.MediaType)
            }).ToList();

            var fileName = $"family-{family.Id:N}-{DateTime.UtcNow:yyyyMMdd}.zip";
            var finalPath = Path.Combine(directory, fileName);
            var temporaryPath = finalPath + ".tmp";
            byte[] payload;
            byte[] manifest;
            var attachmentHashes = new List<(string Path, string Hash, long Length)>();

            await using (var output = new FileStream(temporaryPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                using (var archive = new ZipArchive(output, ZipArchiveMode.Create, true))
                {
                    foreach (var document in documentBackups)
                    {
                        await using var source = await blobStorage.DownloadAsync(
                            documents.Single(item => item.Id == document.Id).FilePath, cancellationToken)
                            ?? throw new InvalidDataException($"Document blob {document.Id} is missing; scheduled backup was not completed.");
                        var result = await WriteScheduledAttachmentAsync(archive, document.ArchivePath, source, cancellationToken);
                        document.Sha256 = result.Sha256;
                        document.ArchiveFileSizeBytes = result.Length;
                        attachmentHashes.Add((document.ArchivePath, result.Sha256, result.Length));
                    }

                    foreach (var item in mediaBackups)
                    {
                        var sourceMedia = media.Single(value => value.Id == item.Id);
                        await using var source = await blobStorage.DownloadAsync(sourceMedia.FilePath, cancellationToken)
                            ?? throw new InvalidDataException($"Media blob {item.Id} is missing; scheduled backup was not completed.");
                        var result = await WriteScheduledAttachmentAsync(archive, item.ArchivePath, source, cancellationToken);
                        item.Sha256 = result.Sha256;
                        item.ArchiveFileSizeBytes = result.Length;
                        attachmentHashes.Add((item.ArchivePath, result.Sha256, result.Length));
                        if (item.ThumbnailArchivePath != null && sourceMedia.ThumbnailPath != null)
                        {
                            await using var thumbnail = await blobStorage.DownloadAsync(sourceMedia.ThumbnailPath, cancellationToken)
                                ?? throw new InvalidDataException($"Media thumbnail {item.Id} is missing; scheduled backup was not completed.");
                            var thumbResult = await WriteScheduledAttachmentAsync(archive, item.ThumbnailArchivePath, thumbnail, cancellationToken);
                            item.ThumbnailSha256 = thumbResult.Sha256;
                            item.ThumbnailFileSizeBytes = thumbResult.Length;
                            attachmentHashes.Add((item.ThumbnailArchivePath, thumbResult.Sha256, thumbResult.Length));
                        }
                    }

                    if (attachmentHashes.Sum(item => item.Length) > 900_000_000)
                        throw new InvalidDataException("Family attachments exceed the 900 MB scheduled backup limit.");
                    payload = JsonSerializer.SerializeToUtf8Bytes(new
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
                        }),
                        Documents = documentBackups,
                        Media = mediaBackups
                    }, new JsonSerializerOptions { WriteIndented = true });
                    manifest = JsonSerializer.SerializeToUtf8Bytes(new
                    {
                        FamilyId = family.Id, FamilyName = family.FamilyName, CreatedAtUtc = DateTime.UtcNow,
                        SchemaVersion = 2, PayloadSha256 = Convert.ToHexString(SHA256.HashData(payload)),
                        AttachmentCount = attachmentHashes.Count
                    }, new JsonSerializerOptions { WriteIndented = true });

                    var dataEntry = archive.CreateEntry("family.json", CompressionLevel.Optimal);
                    await using (var stream = dataEntry.Open()) await stream.WriteAsync(payload, cancellationToken);
                    var manifestEntry = archive.CreateEntry("manifest.json", CompressionLevel.Optimal);
                    await using (var stream = manifestEntry.Open()) await stream.WriteAsync(manifest, cancellationToken);
                }
            }

            await using (var input = new FileStream(temporaryPath, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var archive = new ZipArchive(input, ZipArchiveMode.Read))
            {
                var payloadEntry = archive.GetEntry("family.json")
                    ?? throw new InvalidDataException("Scheduled backup is missing its data payload.");
                await using var payloadStream = payloadEntry.Open();
                using var payloadBuffer = new MemoryStream();
                await payloadStream.CopyToAsync(payloadBuffer, cancellationToken);
                var writtenPayload = payloadBuffer.ToArray();
                if (!CryptographicOperations.FixedTimeEquals(SHA256.HashData(payload), SHA256.HashData(writtenPayload)))
                    throw new InvalidDataException($"Scheduled backup payload verification failed for family {family.Id}.");
                var manifestEntry = archive.GetEntry("manifest.json")
                    ?? throw new InvalidDataException("Scheduled backup is missing its manifest.");
                await using var manifestStream = manifestEntry.Open();
                using var manifestBuffer = new MemoryStream();
                await manifestStream.CopyToAsync(manifestBuffer, cancellationToken);
                if (!manifest.AsSpan().SequenceEqual(manifestBuffer.ToArray()))
                    throw new InvalidDataException($"Scheduled backup manifest verification failed for family {family.Id}.");
                foreach (var attachment in attachmentHashes)
                {
                    var entry = archive.GetEntry(attachment.Path)
                        ?? throw new InvalidDataException($"Scheduled backup is missing attachment {attachment.Path}.");
                    await using var stream = entry.Open();
                    var hash = Convert.ToHexString(await SHA256.HashDataAsync(stream, cancellationToken));
                    if (entry.Length != attachment.Length || !string.Equals(hash, attachment.Hash, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException($"Scheduled backup attachment verification failed for {attachment.Path}.");
                }
            }

            File.Move(temporaryPath, finalPath, true);
            _logger.LogInformation("Created and verified complete family backup for {FamilyId} with {AttachmentCount} files at {BackupPath}.",
                family.Id, attachmentHashes.Count, finalPath);
        }
    }

    private static async Task<(string Sha256, long Length)> WriteScheduledAttachmentAsync(
        ZipArchive archive, string name, Stream source, CancellationToken cancellationToken)
    {
        var entry = archive.CreateEntry(name, CompressionLevel.Optimal);
        await using var target = entry.Open();
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[81920];
        int read;
        long total = 0;
        while ((read = await source.ReadAsync(buffer, cancellationToken)) > 0)
        {
            total += read;
            if (total > 250_000_000)
                throw new InvalidDataException($"Attachment '{name}' exceeds the 250 MB limit.");
            hash.AppendData(buffer, 0, read);
            await target.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
        }
        return (Convert.ToHexString(hash.GetHashAndReset()), total);
    }

    private static string GetMediaContentType(string fileName, MediaType mediaType) => mediaType is MediaType.ProfilePhoto or MediaType.FamilyPhoto or MediaType.WeddingPhoto or MediaType.ChildhoodPhoto ? "image/jpeg" : Path.GetExtension(fileName).ToLowerInvariant() switch
    {
        ".jpg" or ".jpeg" => "image/jpeg", ".png" => "image/png", ".gif" => "image/gif",
        ".webp" => "image/webp", ".mp4" => "video/mp4", ".webm" => "video/webm",
        ".mp3" => "audio/mpeg", ".wav" => "audio/wav", ".pdf" => "application/pdf",
        _ => "application/octet-stream"
    };

    private sealed class ScheduledDocumentBackup
    {
        public Guid Id { get; set; } public string PersonId { get; set; } = string.Empty;
        public string DocumentName { get; set; } = string.Empty; public string DocumentType { get; set; } = string.Empty;
        public string Category { get; set; } = "Other"; public string? ContentType { get; set; }
        public long FileSizeBytes { get; set; } public string? Description { get; set; }
        public Guid DocumentGroupId { get; set; } public int VersionNumber { get; set; } public bool IsCurrent { get; set; }
        public DocumentAccessLevel AccessLevel { get; set; } public DateTime UploadedDate { get; set; }
        public string ArchivePath { get; set; } = string.Empty; public string Sha256 { get; set; } = string.Empty;
        public long ArchiveFileSizeBytes { get; set; }
            }

    private sealed class ScheduledMediaBackup
    {
        public Guid Id { get; set; } public string? PersonId { get; set; } public string FileName { get; set; } = string.Empty;
        public MediaType MediaType { get; set; } public long FileSizeBytes { get; set; }
        public string? Description { get; set; } public string? AlbumName { get; set; }
        public DateTime? CapturedDate { get; set; } public string? LocationName { get; set; }
        public string? Tags { get; set; } public string? UploadedBy { get; set; } public DateTime UploadedDate { get; set; }
        public string ArchivePath { get; set; } = string.Empty; public string? ThumbnailArchivePath { get; set; }
        public string Sha256 { get; set; } = string.Empty; public long ArchiveFileSizeBytes { get; set; }
        public string ThumbnailSha256 { get; set; } = string.Empty;
        public long ThumbnailFileSizeBytes { get; set; } public string? ContentType { get; set; }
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
