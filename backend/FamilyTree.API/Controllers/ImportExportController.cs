using Asp.Versioning;
using FamilyTree.API.Services;
using FamilyTree.Application.Rules;
using System.Globalization;
using System.Text;
using System.Text.Json;
using FamilyTree.Domain.Entities;
using FamilyTree.Domain.Enums;
using FamilyTree.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ClosedXML.Excel;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Security.Claims;
using System.Text.Json.Serialization;
using FamilyTree.Application.Interfaces;

namespace FamilyTree.API.Controllers;

[ApiController]
[Route("api/v{version:apiVersion}/[controller]")]
[ApiVersion("1.0")]
[Authorize]
[ServiceFilter(typeof(FamilyAccessFilter))]
public class ImportExportController : ControllerBase
{
    private readonly FamilyTreeDbContext _dbContext;
    private readonly IFamilyAccessService _familyAccessService;
    private readonly IBlobStorageService _blobStorage;

    public ImportExportController(FamilyTreeDbContext dbContext, IFamilyAccessService familyAccessService, IBlobStorageService blobStorage)
    {
        _dbContext = dbContext;
        _familyAccessService = familyAccessService;
        _blobStorage = blobStorage;
    }

    [HttpGet("family/{familyId:guid}/backup")]
    public async Task<IActionResult> DownloadBackup(Guid familyId, CancellationToken cancellationToken)
    {
        if (!await CanManageBackupAsync(familyId, cancellationToken)) return NotFound();
        var family = await _dbContext.Families.AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == familyId, cancellationToken);
        if (family == null) return NotFound("Family was not found.");

        var model = await BuildExportModel(familyId, cancellationToken);
        await using var output = new MemoryStream();
        using (var archive = new ZipArchive(output, ZipArchiveMode.Create, true))
        {
            foreach (var document in model.Documents)
            {
                await using var source = await _blobStorage.DownloadAsync(document.FilePath, cancellationToken)
                    ?? throw new InvalidDataException($"Document blob {document.Id} is missing; backup was not completed.");
                var documentArchive = await WriteArchiveEntry(archive, document.ArchivePath, source, cancellationToken);
                document.Sha256 = documentArchive.Sha256;
                document.ArchiveFileSizeBytes = documentArchive.Length;
            }
            foreach (var media in model.Media)
            {
                await using var source = await _blobStorage.DownloadAsync(media.FilePath, cancellationToken)
                    ?? throw new InvalidDataException($"Media blob {media.Id} is missing; backup was not completed.");
                var mediaArchive = await WriteArchiveEntry(archive, media.ArchivePath, source, cancellationToken);
                media.Sha256 = mediaArchive.Sha256;
                media.ArchiveFileSizeBytes = mediaArchive.Length;
                if (!string.IsNullOrWhiteSpace(media.ThumbnailPath) && !string.IsNullOrWhiteSpace(media.ThumbnailArchivePath))
                {
                    await using var thumbnail = await _blobStorage.DownloadAsync(media.ThumbnailPath, cancellationToken)
                        ?? throw new InvalidDataException($"Media thumbnail {media.Id} is missing; backup was not completed.");
                    var thumbnailArchive = await WriteArchiveEntry(archive, media.ThumbnailArchivePath, thumbnail, cancellationToken);
                    media.ThumbnailSha256 = thumbnailArchive.Sha256;
                    media.ThumbnailFileSizeBytes = thumbnailArchive.Length;
                }
            }
            if (archive.Entries.Where(entry => entry.FullName.StartsWith("attachments/", StringComparison.Ordinal)).Sum(entry => entry.Length) > 900_000_000)
                throw new InvalidDataException("Family attachments exceed the 900 MB archive limit.");
            var payload = JsonSerializer.SerializeToUtf8Bytes(model, new JsonSerializerOptions { WriteIndented = true });
            var manifest = new BackupManifest
            {
                FamilyId = familyId, FamilyName = family.FamilyName, CreatedAtUtc = DateTime.UtcNow,
                SchemaVersion = 2, PayloadSha256 = Convert.ToHexString(SHA256.HashData(payload)),
                AttachmentCount = model.Documents.Count + model.Media.Count + model.Media.Count(item => item.ThumbnailArchivePath != null)
            };
            await WriteArchiveEntry(archive, "family.json", payload, cancellationToken);
            await WriteArchiveEntry(archive, "manifest.json",
                JsonSerializer.SerializeToUtf8Bytes(manifest, new JsonSerializerOptions { WriteIndented = true }), cancellationToken);
        }

        return File(output.ToArray(), "application/zip",
            $"family-backup-{familyId:N}-{DateTime.UtcNow:yyyyMMddHHmmss}.zip");
    }

    [HttpPost("family/{familyId:guid}/backup/verify")]
    [RequestSizeLimit(1_000_000_000)]
    [RequestFormLimits(MultipartBodyLengthLimit = 1_000_000_000)]
    public async Task<IActionResult> VerifyBackup(Guid familyId, IFormFile file, CancellationToken cancellationToken)
    {
        if (!await CanManageBackupAsync(familyId, cancellationToken)) return NotFound();
        var result = await ReadAndVerifyBackup(file, familyId, cancellationToken);
        if (result.Error != null) return BadRequest(new { valid = false, error = result.Error });
        return Ok(new { valid = true, familyId, result.Manifest!.FamilyName, result.Manifest.CreatedAtUtc,
            result.Manifest.SchemaVersion, sha256 = result.Manifest.PayloadSha256 });
    }

    [HttpPost("family/{familyId:guid}/backup/restore")]
    [RequestSizeLimit(1_000_000_000)]
    [RequestFormLimits(MultipartBodyLengthLimit = 1_000_000_000)]
    public async Task<IActionResult> RestoreBackup(Guid familyId, IFormFile file, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return Unauthorized();
        var access = await _familyAccessService.GetAccessLevelAsync(familyId, userId, cancellationToken);
        if (access is not (FamilyAccessLevel.FamilyOwner or FamilyAccessLevel.FamilyAdmin))
            return NotFound();

        var verified = await ReadAndVerifyBackup(file, familyId, cancellationToken);
        if (verified.Error != null) return BadRequest(new { restored = false, error = verified.Error });

        var model = JsonSerializer.Deserialize<ExportModel>(verified.Payload!, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
        await using var jsonStream = new MemoryStream(verified.Payload!);
        IFormFile jsonFile = new FormFile(jsonStream, 0, jsonStream.Length, "file", "family.json");
        var importResult = await Import(familyId, "json", jsonFile, cancellationToken);
        if (importResult is not OkObjectResult ok)
            return importResult;
        var idMap = (Dictionary<string, Guid>)ok.Value!.GetType().GetProperty("personIdMap")!.GetValue(ok.Value)!;
        await using var archiveStream = file.OpenReadStream();
        using var archive = new ZipArchive(archiveStream, ZipArchiveMode.Read, false);
        var restored = await RestoreBackupAttachmentsAsync(familyId, model, idMap, archive, cancellationToken);
        return Ok(new { restored = true, verification = "passed", import = ok.Value, attachments = restored });
    }

    private async Task<bool> CanManageBackupAsync(Guid familyId, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
            return false;
        var access = await _familyAccessService.GetAccessLevelAsync(familyId, userId, cancellationToken);
        return access is FamilyAccessLevel.FamilyOwner or FamilyAccessLevel.FamilyAdmin;
    }

    private static async Task WriteArchiveEntry(ZipArchive archive, string name, byte[] content, CancellationToken cancellationToken)
    {
        var entry = archive.CreateEntry(name, CompressionLevel.Optimal);
        await using var stream = entry.Open();
        await stream.WriteAsync(content, cancellationToken);
    }

    private static async Task<(byte[]? Payload, BackupManifest? Manifest, string? Error)> ReadAndVerifyBackup(
        IFormFile? file, Guid expectedFamilyId, CancellationToken cancellationToken)
    {
        if (file == null || file.Length == 0 || file.Length > 1_000_000_000)
            return (null, null, "A non-empty backup archive up to 1 GB is required.");

        try
        {
            await using var input = file.OpenReadStream();
            using var archive = new ZipArchive(input, ZipArchiveMode.Read, false);
            var payloadEntry = archive.GetEntry("family.json");
            var manifestEntry = archive.GetEntry("manifest.json");
            if (payloadEntry == null || manifestEntry == null ||
                payloadEntry.Length > 100_000_000 || manifestEntry.Length > 64_000)
                return (null, null, "The archive is missing required files or exceeds the allowed size.");

            await using var payloadStream = payloadEntry.Open();
            using var payloadBuffer = new MemoryStream();
            await payloadStream.CopyToAsync(payloadBuffer, cancellationToken);
            var payload = payloadBuffer.ToArray();

            await using var manifestStream = manifestEntry.Open();
            var manifest = await JsonSerializer.DeserializeAsync<BackupManifest>(manifestStream,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true }, cancellationToken);
            if (manifest == null || manifest.SchemaVersion is not (1 or 2) || manifest.FamilyId != expectedFamilyId)
                return (null, null, "The backup family or schema version does not match.");

            var actualHash = Convert.ToHexString(SHA256.HashData(payload));
            if (!CryptographicOperations.FixedTimeEquals(
                    Convert.FromHexString(actualHash), Convert.FromHexString(manifest.PayloadSha256 ?? string.Empty)))
                return (null, null, "Backup integrity verification failed. The payload checksum does not match.");

            var model = JsonSerializer.Deserialize<ExportModel>(payload,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                ?? throw new InvalidDataException("Backup data is empty or invalid.");
            if (manifest.SchemaVersion >= 2)
            {
                long expandedBytes = 0;
                foreach (var attachment in GetAttachmentEntries(model))
                {
                    var entry = archive.GetEntry(attachment.Path);
                    if (entry == null || (attachment.Length.HasValue && entry.Length != attachment.Length.Value) || entry.Length > 250_000_000)
                        return (null, null, $"Backup attachment '{attachment.Path}' is missing or exceeds the allowed size.");
                    expandedBytes += entry.Length;
                    if (expandedBytes > 900_000_000)
                        return (null, null, "The expanded backup attachments exceed the 900 MB limit.");
                    await using var attachmentStream = entry.Open();
                    var hash = Convert.ToHexString(await SHA256.HashDataAsync(attachmentStream, cancellationToken));
                    if (!string.Equals(hash, attachment.Sha256, StringComparison.OrdinalIgnoreCase))
                        return (null, null, $"Backup attachment integrity verification failed for '{attachment.Path}'.");
                }
                if (manifest.AttachmentCount != GetAttachmentEntries(model).Count)
                    return (null, null, "The backup attachment manifest is incomplete.");
            }
            return (payload, manifest, null);
        }
        catch (Exception exception) when (exception is InvalidDataException or IOException or
                                           JsonException or FormatException or ArgumentException)
        {
            return (null, null, "The uploaded file is not a valid family backup archive.");
        }
    }

    private sealed class BackupManifest
    {
        public Guid FamilyId { get; set; }
        public string FamilyName { get; set; } = string.Empty;
        public DateTime CreatedAtUtc { get; set; }
        public int SchemaVersion { get; set; }
        public string PayloadSha256 { get; set; } = string.Empty;
        public int AttachmentCount { get; set; }
    }

    [HttpGet("family/{familyId:guid}/export/{format}")]
    public async Task<IActionResult> Export(Guid familyId, string format, CancellationToken cancellationToken)
    {
        var family = await _dbContext.Families.AsNoTracking().FirstOrDefaultAsync(item => item.Id == familyId, cancellationToken);
        if (family == null)
            return NotFound("Family was not found.");

        var model = await BuildExportModel(familyId, cancellationToken);
        var normalizedFormat = format.ToLowerInvariant();
        return normalizedFormat switch
        {
            "json" => File(JsonSerializer.SerializeToUtf8Bytes(model, new JsonSerializerOptions { WriteIndented = true }), "application/json", $"{family.FamilyName}.json"),
            "csv" => File(Encoding.UTF8.GetBytes(ToCsv(model)), "text/csv", $"{family.FamilyName}.csv"),
            "gedcom" or "ged" => File(Encoding.UTF8.GetBytes(ToGedcom(model)), "application/x-gedcom", $"{family.FamilyName}.ged"),
            "excel" or "xlsx" => File(ToExcel(model, family), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"{family.FamilyName}.xlsx"),
            "svg" => File(Encoding.UTF8.GetBytes(ToSvg(model, family.FamilyName)), "image/svg+xml", $"{family.FamilyName}.svg"),
            "pdf" => BadRequest("PDF export requires a configured binary document provider."),
            _ => BadRequest("Supported export formats are JSON, CSV, GEDCOM, Excel, and SVG.")
        };
    }

    [HttpGet("excel-template")]
    public IActionResult ExcelTemplate() => File(CreateExcelTemplate(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "family-tree-template.xlsx");

    [HttpPost("family/{familyId:guid}/import/gedcom/validate")]
    [RequestSizeLimit(25_000_000)]
    public async Task<IActionResult> ValidateGedcomImport(Guid familyId, IFormFile file, CancellationToken cancellationToken)
    {
        if (!await _dbContext.Families.AnyAsync(item => item.Id == familyId, cancellationToken))
            return NotFound("Family was not found.");
        if (file == null || file.Length == 0 || file.Length > 25_000_000)
            return BadRequest("A non-empty GEDCOM file up to 25 MB is required.");
        using var reader = new StreamReader(file.OpenReadStream(), Encoding.UTF8, true);
        var content = await reader.ReadToEndAsync(cancellationToken);
        var model = ParseGedcom(content);
        var validation = ValidateImportedModel(model);
        return Ok(new
        {
            valid = validation.Errors.Count == 0,
            people = model.People.Count,
            relationships = model.Relationships.Count,
            marriages = model.Marriages.Count,
            errors = validation.Errors,
            warnings = validation.Warnings
        });
    }

    [HttpPost("family/{familyId:guid}/import/{format}")]
    [RequestSizeLimit(25_000_000)]
    public async Task<IActionResult> Import(Guid familyId, string format, IFormFile file, CancellationToken cancellationToken)
    {
        if (file == null || file.Length == 0)
            return BadRequest("An import file is required.");
        if (!await _dbContext.Families.AnyAsync(item => item.Id == familyId, cancellationToken))
            return NotFound("Family was not found.");

        if (format.Equals("excel", StringComparison.OrdinalIgnoreCase) || format.Equals("xlsx", StringComparison.OrdinalIgnoreCase))
            return await ImportExcel(familyId, file, cancellationToken);

        using var stream = file.OpenReadStream();
        using var reader = new StreamReader(stream);
        var content = await reader.ReadToEndAsync(cancellationToken);
        var normalizedFormat = format.ToLowerInvariant();
        var imported = normalizedFormat switch
        {
            "json" => ParseJson(content),
            "csv" => ParseCsv(content),
            "gedcom" or "ged" => ParseGedcom(content),
            _ => null
        };

        if (imported == null)
            return BadRequest("Supported import formats are JSON, CSV, and GEDCOM.");

        var validation = ValidateImportedModel(imported);
        if (validation.Errors.Count > 0)
            return BadRequest(new { message = "The import contains invalid people or relationships.", errors = validation.Errors, warnings = validation.Warnings });

        await using var importTransaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        var idMap = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        foreach (var sourcePerson in imported.People)
        {
            var person = new Person
            {
                Id = Guid.NewGuid(),
                FamilyId = familyId,
                FirstName = sourcePerson.FirstName,
                MiddleName = sourcePerson.MiddleName,
                LastName = sourcePerson.LastName,
                Gender = sourcePerson.Gender,
                DateOfBirth = sourcePerson.DateOfBirth,
                DateOfDeath = sourcePerson.DateOfDeath,
                IsAlive = !sourcePerson.DateOfDeath.HasValue
            };
            _dbContext.Persons.Add(person);
            if (!string.IsNullOrWhiteSpace(sourcePerson.ExternalId))
                idMap[sourcePerson.ExternalId] = person.Id;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        foreach (var relationship in imported.Relationships)
        {
            if (!idMap.TryGetValue(relationship.From, out var fromId) || !idMap.TryGetValue(relationship.To, out var toId))
                continue;
            await AddNormalizedRelationship(familyId, fromId, toId, relationship.Type, cancellationToken);
        }

        // GEDCOM FAM records carry marriage metadata separately from spouse links.
        // Apply that metadata after links have been normalized into Marriage entities.
        foreach (var sourceMarriage in imported.Marriages)
        {
            if (!idMap.TryGetValue(sourceMarriage.Person1Id, out var person1Id) ||
                !idMap.TryGetValue(sourceMarriage.Person2Id, out var person2Id))
                continue;

            var marriage = await _dbContext.Marriages.FirstOrDefaultAsync(item =>
                item.FamilyId == familyId &&
                ((item.Person1Id == person1Id && item.Person2Id == person2Id) ||
                 (item.Person1Id == person2Id && item.Person2Id == person1Id)), cancellationToken);
            if (marriage == null)
            {
                marriage = new Marriage
                {
                    Id = Guid.NewGuid(),
                    FamilyId = familyId,
                    Person1Id = person1Id,
                    Person2Id = person2Id,
                    CreatedDate = DateTime.UtcNow
                };
                _dbContext.Marriages.Add(marriage);
            }
            marriage.MarriageDate = sourceMarriage.Date;
            marriage.MarriagePlace = sourceMarriage.Place;
        }

        foreach (var sourceLocation in imported.Locations)
        {
            Guid? personId = null;
            if (!string.IsNullOrWhiteSpace(sourceLocation.PersonId))
            {
                if (!idMap.TryGetValue(sourceLocation.PersonId, out var mappedPersonId))
                    continue;
                personId = mappedPersonId;
            }
            _dbContext.Locations.Add(new Location
            {
                Id = Guid.NewGuid(), FamilyId = familyId, PersonId = personId,
                LocationName = sourceLocation.Name, Country = sourceLocation.Country, State = sourceLocation.State,
                City = sourceLocation.City, Village = sourceLocation.Village,
                Latitude = sourceLocation.Latitude, Longitude = sourceLocation.Longitude,
                CreatedDate = DateTime.UtcNow
            });
        }

        foreach (var sourceEvent in imported.Events)
        {
            Guid? personId = null;
            if (!string.IsNullOrWhiteSpace(sourceEvent.PersonId))
            {
                if (!idMap.TryGetValue(sourceEvent.PersonId, out var mappedPersonId))
                    continue;
                personId = mappedPersonId;
            }
            _dbContext.FamilyEvents.Add(new FamilyEvent
            {
                Id = Guid.NewGuid(), FamilyId = familyId, PersonId = personId,
                EventType = sourceEvent.Type, EventDate = sourceEvent.Date, Location = sourceEvent.Location,
                Title = sourceEvent.Title, Description = sourceEvent.Description,
                CreatedDate = DateTime.UtcNow
            });
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        await importTransaction.CommitAsync(cancellationToken);
        return Ok(new
        {
            personIdMap = idMap,
            importedPeople = imported.People.Count,
            importedRelationships = imported.Relationships.Count,
            importedMarriages = imported.Marriages.Count,
            importedLocations = imported.Locations.Count,
            importedEvents = imported.Events.Count
        });
    }

    private async Task<IActionResult> ImportExcel(Guid familyId, IFormFile file, CancellationToken cancellationToken)
    {
        using var stream = file.OpenReadStream();
        using var workbook = new XLWorkbook(stream);
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        var family = await _dbContext.Families.FirstAsync(item => item.Id == familyId, cancellationToken);
        var familySheet = workbook.Worksheets.FirstOrDefault(sheet => sheet.Name.Equals("Family", StringComparison.OrdinalIgnoreCase));
        if (familySheet != null)
        {
            family.FamilyName = Cell(familySheet, 2, 1) ?? family.FamilyName;
            family.Description = Cell(familySheet, 2, 2) ?? family.Description;
            family.FamilyCode = Cell(familySheet, 2, 3) ?? family.FamilyCode;
            family.Origin = Cell(familySheet, 2, 4) ?? family.Origin;
            family.Country = Cell(familySheet, 2, 5) ?? family.Country;
            family.Region = Cell(familySheet, 2, 6) ?? family.Region;
            if (bool.TryParse(Cell(familySheet, 2, 7), out var isPrivate)) family.IsPrivate = isPrivate;
        }

        var people = await _dbContext.Persons.Where(person => person.FamilyId == familyId).ToDictionaryAsync(person => person.Id.ToString(), cancellationToken);
        var idMap = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        var peopleSheet = workbook.Worksheets.FirstOrDefault(sheet => sheet.Name.Equals("Persons", StringComparison.OrdinalIgnoreCase));
        var importedPeople = 0;
        if (peopleSheet != null)
        {
            foreach (var row in peopleSheet.RowsUsed().Skip(1))
            {
                var externalId = row.Cell(1).GetString().Trim();
                var person = externalId.Length > 0 && people.TryGetValue(externalId, out var existing) ? existing : new Person { Id = Guid.NewGuid(), FamilyId = familyId, CreatedDate = DateTime.UtcNow };
                person.FirstName = row.Cell(2).GetString().Trim();
                person.MiddleName = NullIfEmpty(row.Cell(3).GetString());
                person.LastName = row.Cell(4).GetString().Trim();
                person.Gender = Enum.TryParse(row.Cell(5).GetString(), true, out Gender gender) ? gender : Gender.Other;
                person.DateOfBirth = ExcelDate(row.Cell(6));
                person.DateOfDeath = ExcelDate(row.Cell(7));
                person.IsAlive = !person.DateOfDeath.HasValue;
                if (person.Id == Guid.Empty) person.Id = Guid.NewGuid();
                if (_dbContext.Entry(person).State == EntityState.Detached) _dbContext.Persons.Add(person);
                if (!string.IsNullOrWhiteSpace(externalId)) idMap[externalId] = person.Id;
                importedPeople++;
            }
        }
        await _dbContext.SaveChangesAsync(cancellationToken);

        var importedRelationships = 0;
        var relationshipsSheet = workbook.Worksheets.FirstOrDefault(sheet => sheet.Name.Equals("Relationships", StringComparison.OrdinalIgnoreCase));
        if (relationshipsSheet != null)
        {
            foreach (var row in relationshipsSheet.RowsUsed().Skip(1))
            {
                if (!idMap.TryGetValue(row.Cell(1).GetString().Trim(), out var fromId) || !idMap.TryGetValue(row.Cell(2).GetString().Trim(), out var toId) || fromId == toId) continue;
                var type = Enum.TryParse(row.Cell(3).GetString(), true, out RelationshipType relationshipType)
                    ? relationshipType
                    : RelationshipType.Partner;
                await AddNormalizedRelationship(familyId, fromId, toId, type, cancellationToken);
                importedRelationships++;
            }
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
        return Ok(new { updatedFamily = familySheet != null, importedPeople, importedRelationships });
    }

    private static (List<string> Errors, List<string> Warnings) ValidateImportedModel(ExportModel model)
    {
        var errors = new List<string>();
        var warnings = new List<string>();
        if (model.People.Count == 0) errors.Add("No individual records were found.");
        if (model.People.Count > 50_000) errors.Add("The import exceeds the 50,000-person limit.");

        var duplicateIds = model.People.Where(person => !string.IsNullOrWhiteSpace(person.ExternalId))
            .GroupBy(person => person.ExternalId, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1).Select(group => group.Key).ToList();
        foreach (var id in duplicateIds) errors.Add($"Duplicate individual reference '{id}'.");
        var personIds = model.People.Select(person => person.ExternalId)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var person in model.People)
        {
            if (string.IsNullOrWhiteSpace(person.ExternalId)) errors.Add("An individual is missing its GEDCOM identifier.");
            if (string.IsNullOrWhiteSpace(person.FirstName) && string.IsNullOrWhiteSpace(person.LastName))
                warnings.Add($"Individual '{person.ExternalId}' has no name.");
            if (person.DateOfBirth.HasValue && person.DateOfDeath.HasValue && person.DateOfDeath < person.DateOfBirth)
                errors.Add($"Individual '{person.ExternalId}' has a death date before the birth date.");
        }

        var duplicateRelationships = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var parentEdges = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var relationship in model.Relationships)
        {
            if (string.IsNullOrWhiteSpace(relationship.From) || string.IsNullOrWhiteSpace(relationship.To) ||
                !personIds.Contains(relationship.From) || !personIds.Contains(relationship.To))
            {
                errors.Add($"Relationship '{relationship.From}' to '{relationship.To}' references an unknown individual.");
                continue;
            }
            if (string.Equals(relationship.From, relationship.To, StringComparison.OrdinalIgnoreCase))
            {
                errors.Add($"Individual '{relationship.From}' cannot be related to themself.");
                continue;
            }
            var key = $"{relationship.From}|{relationship.To}|{relationship.Type}";
            if (!duplicateRelationships.Add(key)) warnings.Add($"Duplicate relationship '{key}' will be ignored.");
            if (relationship.Type is RelationshipType.Child or RelationshipType.Son or RelationshipType.Daughter or
                RelationshipType.BiologicalChild or RelationshipType.AdoptedChild or RelationshipType.StepChild or RelationshipType.FosterChild)
            {
                if (!parentEdges.TryGetValue(relationship.To, out var children))
                    parentEdges[relationship.To] = children = new List<string>();
                children.Add(relationship.From);
            }
        }

        var spousePairs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var marriage in model.Marriages)
        {
            if (!personIds.Contains(marriage.Person1Id) || !personIds.Contains(marriage.Person2Id))
                errors.Add($"Marriage references an unknown individual ('{marriage.Person1Id}', '{marriage.Person2Id}').");
            else if (string.Equals(marriage.Person1Id, marriage.Person2Id, StringComparison.OrdinalIgnoreCase))
                errors.Add($"Individual '{marriage.Person1Id}' cannot be married to themself.");
            else
            {
                var pair = string.Compare(marriage.Person1Id, marriage.Person2Id, StringComparison.OrdinalIgnoreCase) < 0
                    ? $"{marriage.Person1Id}|{marriage.Person2Id}" : $"{marriage.Person2Id}|{marriage.Person1Id}";
                if (!spousePairs.Add(pair)) warnings.Add($"Duplicate marriage '{pair}' will be consolidated.");
            }
        }

        var inDegree = personIds.ToDictionary(id => id, _ => 0, StringComparer.OrdinalIgnoreCase);
        foreach (var children in parentEdges.Values)
            foreach (var child in children)
                if (inDegree.ContainsKey(child)) inDegree[child]++;
        var ready = new Queue<string>(inDegree.Where(item => item.Value == 0).Select(item => item.Key));
        var visitedCount = 0;
        while (ready.Count > 0)
        {
            var parent = ready.Dequeue();
            visitedCount++;
            if (!parentEdges.TryGetValue(parent, out var children)) continue;
            foreach (var child in children)
                if (inDegree.ContainsKey(child) && --inDegree[child] == 0) ready.Enqueue(child);
        }
        if (visitedCount != personIds.Count)
            errors.Add("The parent-child relationships contain a cycle.");

        if (model.Relationships.Count == 0 && model.Marriages.Count == 0)
            warnings.Add("No family relationships were found; only individual records will be imported.");
        return (errors.Distinct().ToList(), warnings.Distinct().ToList());
    }

    private async Task AddNormalizedRelationship(
        Guid familyId,
        Guid fromPersonId,
        Guid toPersonId,
        RelationshipType requestedType,
        CancellationToken cancellationToken)
    {
        if (requestedType is RelationshipType.Husband or RelationshipType.Wife or
            RelationshipType.Spouse or RelationshipType.Partner)
        {
            var marriageExists = await _dbContext.Marriages.AnyAsync(marriage =>
                marriage.FamilyId == familyId &&
                ((marriage.Person1Id == fromPersonId && marriage.Person2Id == toPersonId) ||
                 (marriage.Person1Id == toPersonId && marriage.Person2Id == fromPersonId)),
                cancellationToken);
            if (!marriageExists)
            {
                _dbContext.Marriages.Add(new Marriage
                {
                    Id = Guid.NewGuid(),
                    FamilyId = familyId,
                    Person1Id = fromPersonId,
                    Person2Id = toPersonId,
                    CreatedDate = DateTime.UtcNow
                });
            }
            return;
        }

        var normalized = RelationshipNormalizer.Normalize(fromPersonId, toPersonId, requestedType);
        var exists = await _dbContext.Relationships.AnyAsync(item =>
            item.PersonId == normalized.PersonId &&
            item.RelatedPersonId == normalized.RelatedPersonId &&
            item.Category == normalized.Category &&
            item.Subtype == normalized.Subtype,
            cancellationToken);
        if (exists)
            return;

        _dbContext.Relationships.Add(new Relationship
        {
            Id = Guid.NewGuid(),
            PersonId = normalized.PersonId,
            RelatedPersonId = normalized.RelatedPersonId,
            RelationshipType = normalized.RelationshipType,
            Category = normalized.Category,
            Subtype = normalized.Subtype,
            CreatedDate = DateTime.UtcNow
        });
    }

    private static byte[] ToExcel(ExportModel model, Family family)
    {
        using var workbook = new XLWorkbook();
        var familySheet = workbook.Worksheets.Add("Family");
        familySheet.Cell(1, 1).Value = "FamilyName"; familySheet.Cell(1, 2).Value = "Description"; familySheet.Cell(1, 3).Value = "FamilyCode"; familySheet.Cell(1, 4).Value = "Origin"; familySheet.Cell(1, 5).Value = "Country"; familySheet.Cell(1, 6).Value = "Region"; familySheet.Cell(1, 7).Value = "IsPrivate";
        familySheet.Cell(2, 1).Value = family.FamilyName; familySheet.Cell(2, 2).Value = family.Description; familySheet.Cell(2, 3).Value = family.FamilyCode; familySheet.Cell(2, 4).Value = family.Origin; familySheet.Cell(2, 5).Value = family.Country; familySheet.Cell(2, 6).Value = family.Region; familySheet.Cell(2, 7).Value = family.IsPrivate;
        AddExcelHeaders(familySheet);
        var peopleSheet = workbook.Worksheets.Add("Persons");
        var personHeaders = new[] { "ExternalId", "FirstName", "MiddleName", "LastName", "Gender", "DateOfBirth", "DateOfDeath" };
        for (var index = 0; index < personHeaders.Length; index++) peopleSheet.Cell(1, index + 1).Value = personHeaders[index];
        for (var row = 0; row < model.People.Count; row++) { var person = model.People[row]; peopleSheet.Cell(row + 2, 1).Value = person.ExternalId; peopleSheet.Cell(row + 2, 2).Value = person.FirstName; peopleSheet.Cell(row + 2, 3).Value = person.MiddleName; peopleSheet.Cell(row + 2, 4).Value = person.LastName; peopleSheet.Cell(row + 2, 5).Value = person.Gender.ToString(); if (person.DateOfBirth.HasValue) peopleSheet.Cell(row + 2, 6).Value = person.DateOfBirth.Value; if (person.DateOfDeath.HasValue) peopleSheet.Cell(row + 2, 7).Value = person.DateOfDeath.Value; }
        AddExcelHeaders(peopleSheet);
        var relationshipSheet = workbook.Worksheets.Add("Relationships");
        foreach (var header in new[] { "FromExternalId", "ToExternalId", "RelationshipType" }.Select((value, index) => (value, index))) relationshipSheet.Cell(1, header.index + 1).Value = header.value;
        for (var row = 0; row < model.Relationships.Count; row++) { relationshipSheet.Cell(row + 2, 1).Value = model.Relationships[row].From; relationshipSheet.Cell(row + 2, 2).Value = model.Relationships[row].To; relationshipSheet.Cell(row + 2, 3).Value = model.Relationships[row].Type.ToString(); }
        AddExcelHeaders(relationshipSheet);
        using var stream = new MemoryStream(); workbook.SaveAs(stream); return stream.ToArray();
    }

    private static byte[] CreateExcelTemplate() => ToExcel(new ExportModel { People = { new ExportPerson { ExternalId = "person-001", FirstName = "John", LastName = "Doe", Gender = Gender.Male } }, Relationships = { new ExportRelationship { From = "person-001", To = "person-002", Type = RelationshipType.Spouse } } }, new Family { FamilyName = "Your Family", Description = "Replace this sample data", FamilyCode = "YOUR-FAMILY", IsPrivate = true });
    private static void AddExcelHeaders(IXLWorksheet sheet) { sheet.Row(1).Style.Font.Bold = true; sheet.Columns().AdjustToContents(); }
    private static string? Cell(IXLWorksheet sheet, int row, int column) => NullIfEmpty(sheet.Cell(row, column).GetString());
    private static string? NullIfEmpty(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static DateTime? ExcelDate(IXLCell cell) => cell.TryGetValue<DateTime>(out var date) ? date : DateTime.TryParse(cell.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.None, out date) ? date : null;

    private async Task<ExportModel> BuildExportModel(Guid familyId, CancellationToken cancellationToken)
    {
        var people = await _dbContext.Persons.AsNoTracking().Where(item => item.FamilyId == familyId).ToListAsync(cancellationToken);
        var ids = people.Select(item => item.Id).ToHashSet();
        var relationships = await _dbContext.Relationships.AsNoTracking()
            .Where(item => ids.Contains(item.PersonId) && ids.Contains(item.RelatedPersonId))
            .ToListAsync(cancellationToken);
        var locations = await _dbContext.Locations.AsNoTracking().Where(item => ids.Contains(item.PersonId ?? Guid.Empty)).ToListAsync(cancellationToken);
        var marriages = await _dbContext.Marriages.AsNoTracking().Where(item => item.FamilyId == familyId).ToListAsync(cancellationToken);
        var events = await _dbContext.FamilyEvents.AsNoTracking().Where(item => item.FamilyId == familyId).ToListAsync(cancellationToken);
        var documents = await _dbContext.Documents.AsNoTracking().Where(item => ids.Contains(item.PersonId)).ToListAsync(cancellationToken);
        var media = await _dbContext.Media.AsNoTracking().Where(item => item.FamilyId == familyId).ToListAsync(cancellationToken);

        return new ExportModel
        {
            People = people.Select(person => new ExportPerson
            {
                ExternalId = person.Id.ToString(), FirstName = person.FirstName, MiddleName = person.MiddleName,
                LastName = person.LastName, Gender = person.Gender, DateOfBirth = person.DateOfBirth, DateOfDeath = person.DateOfDeath
            }).ToList(),
            Relationships = relationships.Select(item => new ExportRelationship { From = item.PersonId.ToString(), To = item.RelatedPersonId.ToString(), Type = item.RelationshipType }).ToList(),
            Locations = locations.Select(item => new ExportLocation { PersonId = item.PersonId?.ToString(), Name = item.LocationName, Country = item.Country, State = item.State, City = item.City, Village = item.Village, Latitude = item.Latitude, Longitude = item.Longitude }).ToList(),
            Marriages = marriages.Select(item => new ExportMarriage { Person1Id = item.Person1Id.ToString(), Person2Id = item.Person2Id.ToString(), Date = item.MarriageDate, Place = item.MarriagePlace }).ToList(),
            Events = events.Select(item => new ExportEvent { PersonId = item.PersonId?.ToString(), Type = item.EventType, Date = item.EventDate, Title = item.Title, Location = item.Location, Description = item.Description }).ToList(),
            Documents = documents.Select(item => new BackupDocument { Id = item.Id, PersonId = item.PersonId.ToString(), DocumentName = item.DocumentName, DocumentType = item.DocumentType, Category = item.Category, ContentType = item.ContentType, FileSizeBytes = item.FileSizeBytes, Description = item.Description, DocumentGroupId = item.DocumentGroupId, VersionNumber = item.VersionNumber, IsCurrent = item.IsCurrent, AccessLevel = item.AccessLevel, UploadedDate = item.UploadedDate, FilePath = item.FilePath, ArchivePath = $"attachments/documents/{item.Id:N}/file" }).ToList(),
            Media = media.Select(item => new BackupMedia { Id = item.Id, PersonId = item.PersonId?.ToString(), FileName = item.FileName, MediaType = item.MediaType, FilePath = item.FilePath, ThumbnailPath = item.ThumbnailPath, FileSizeBytes = item.FileSizeBytes, Description = item.Description, AlbumName = item.AlbumName, CapturedDate = item.CapturedDate, LocationName = item.LocationName, Tags = item.Tags, UploadedBy = item.UploadedBy, UploadedDate = item.UploadedDate, ContentType = GetMediaContentType(item.FileName, item.MediaType), ArchivePath = $"attachments/media/{item.Id:N}/file", ThumbnailArchivePath = item.ThumbnailPath == null ? null : $"attachments/media/{item.Id:N}/thumbnail" }).ToList()
        };
    }

    private async Task<object> RestoreBackupAttachmentsAsync(Guid familyId, ExportModel model, Dictionary<string, Guid> idMap, ZipArchive archive, CancellationToken cancellationToken)
    {
        var restoredDocuments = 0;
        var restoredMedia = 0;
        foreach (var item in model.Documents)
        {
            if (!Guid.TryParse(item.PersonId, out var oldPersonId) || !idMap.TryGetValue(oldPersonId.ToString(), out var personId)) continue;
            var entry = archive.GetEntry(item.ArchivePath) ?? throw new InvalidDataException("A verified document attachment is missing.");
            await using var source = entry.Open();
            var path = await _blobStorage.UploadAsync(source, Path.GetFileName(item.DocumentName), item.ContentType ?? item.DocumentType, cancellationToken);
            _dbContext.Documents.Add(new Document { Id = Guid.NewGuid(), PersonId = personId, DocumentName = item.DocumentName, DocumentType = item.DocumentType, Category = item.Category, FilePath = path, ContentType = item.ContentType, FileSizeBytes = item.FileSizeBytes, Description = item.Description, DocumentGroupId = item.DocumentGroupId, VersionNumber = item.VersionNumber, IsCurrent = item.IsCurrent, AccessLevel = item.AccessLevel, UploadedDate = item.UploadedDate, CreatedDate = DateTime.UtcNow });
            restoredDocuments++;
        }
        foreach (var item in model.Media)
        {
            Guid? personId = null;
            if (!string.IsNullOrWhiteSpace(item.PersonId) && Guid.TryParse(item.PersonId, out var oldPersonId) && idMap.TryGetValue(oldPersonId.ToString(), out var mappedPersonId)) personId = mappedPersonId;
            var entry = archive.GetEntry(item.ArchivePath) ?? throw new InvalidDataException("A verified media attachment is missing.");
            await using var source = entry.Open();
            var path = await _blobStorage.UploadAsync(source, Path.GetFileName(item.FileName), item.ContentType ?? GetMediaContentType(item.FileName, item.MediaType), cancellationToken);
            string? thumbnailPath = null;
            if (!string.IsNullOrWhiteSpace(item.ThumbnailArchivePath))
            {
                var thumbnail = archive.GetEntry(item.ThumbnailArchivePath) ?? throw new InvalidDataException("A verified media thumbnail is missing.");
                await using var thumbnailSource = thumbnail.Open();
                thumbnailPath = await _blobStorage.UploadAsync(thumbnailSource, $"thumb-{Guid.NewGuid():N}.jpg", "image/jpeg", cancellationToken);
            }
            _dbContext.Media.Add(new Media { Id = Guid.NewGuid(), FamilyId = familyId, PersonId = personId, FileName = item.FileName, MediaType = item.MediaType, FilePath = path, ThumbnailPath = thumbnailPath, FileSizeBytes = item.FileSizeBytes, Description = item.Description, AlbumName = item.AlbumName, CapturedDate = item.CapturedDate, LocationName = item.LocationName, Tags = item.Tags, UploadedBy = item.UploadedBy, UploadedDate = item.UploadedDate, CreatedDate = DateTime.UtcNow });
            restoredMedia++;
        }
        await _dbContext.SaveChangesAsync(cancellationToken);
        return new { restoredDocuments, restoredMedia };
    }

    private static string GetMediaContentType(string fileName, MediaType mediaType) => mediaType is MediaType.ProfilePhoto or MediaType.FamilyPhoto or MediaType.WeddingPhoto or MediaType.ChildhoodPhoto ? "image/jpeg" : Path.GetExtension(fileName).ToLowerInvariant() switch { ".jpg" or ".jpeg" => "image/jpeg", ".png" => "image/png", ".gif" => "image/gif", ".webp" => "image/webp", ".mp4" => "video/mp4", ".webm" => "video/webm", ".mp3" => "audio/mpeg", ".wav" => "audio/wav", ".pdf" => "application/pdf", _ => "application/octet-stream" };

    private static List<(string Path, string Sha256, long? Length)> GetAttachmentEntries(ExportModel model)
    {
        var entries = new List<(string Path, string Sha256, long? Length)>();
        entries.AddRange(model.Documents.Select(item => (item.ArchivePath, item.Sha256, (long?)item.ArchiveFileSizeBytes)));
        entries.AddRange(model.Media.Select(item => (item.ArchivePath, item.Sha256, (long?)item.ArchiveFileSizeBytes)));
        entries.AddRange(model.Media.Where(item => item.ThumbnailArchivePath != null).Select(item => (item.ThumbnailArchivePath!, item.ThumbnailSha256, (long?)item.ThumbnailFileSizeBytes)));
        return entries;
    }

    private static async Task<(string Sha256, long Length)> WriteArchiveEntry(ZipArchive archive, string name, Stream source, CancellationToken cancellationToken)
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
            if (total > 250_000_000) throw new InvalidDataException($"Attachment '{name}' exceeds the 250 MB limit.");
            hash.AppendData(buffer, 0, read);
            await target.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
        }
        return (Convert.ToHexString(hash.GetHashAndReset()), total);
    }

    private static string ToCsv(ExportModel model)
    {
        var builder = new StringBuilder("ExternalId,FirstName,MiddleName,LastName,Gender,DateOfBirth,DateOfDeath\n");
        foreach (var person in model.People)
            builder.AppendLine(string.Join(',', new[] { person.ExternalId, person.FirstName, person.MiddleName, person.LastName, person.Gender.ToString(), person.DateOfBirth?.ToString("yyyy-MM-dd"), person.DateOfDeath?.ToString("yyyy-MM-dd") }.Select(EscapeCsv)));
        return builder.ToString();
    }

    private static string ToGedcom(ExportModel model)
    {
        var builder = new StringBuilder("0 HEAD\n1 SOUR FamilyTreeManagement\n1 GEDC\n2 VERS 5.5.1\n2 FORM LINEAGE-LINKED\n1 CHAR UTF-8\n");
        foreach (var person in model.People)
        {
            builder.AppendLine($"0 @{person.ExternalId}@ INDI");
            var given = string.Join(' ', new[] { person.FirstName, person.MiddleName }.Where(value => !string.IsNullOrWhiteSpace(value)));
            builder.AppendLine($"1 NAME {given} /{person.LastName}/");
            builder.AppendLine($"1 SEX {(person.Gender == Gender.Female ? "F" : person.Gender == Gender.Male ? "M" : "U")}");
            if (person.DateOfBirth.HasValue) builder.AppendLine($"1 BIRT\n2 DATE {person.DateOfBirth.Value.ToString("dd MMM yyyy", CultureInfo.InvariantCulture)}");
            if (person.DateOfDeath.HasValue) builder.AppendLine($"1 DEAT\n2 DATE {person.DateOfDeath.Value.ToString("dd MMM yyyy", CultureInfo.InvariantCulture)}");
        }

        var personById = model.People.ToDictionary(person => person.ExternalId, StringComparer.OrdinalIgnoreCase);
        var representedParents = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var familyNumber = 0;
        void WriteFamily(string? firstId, string? secondId, ExportMarriage? marriage, IEnumerable<string> childIds)
        {
            familyNumber++;
            builder.AppendLine($"0 @F{familyNumber}@ FAM");
            var first = firstId != null && personById.TryGetValue(firstId, out var firstPerson) ? firstPerson : null;
            var second = secondId != null && personById.TryGetValue(secondId, out var secondPerson) ? secondPerson : null;
            var husbandId = first?.Gender == Gender.Male ? firstId : second?.Gender == Gender.Male ? secondId :
                first?.Gender == Gender.Female ? secondId : firstId;
            var wifeId = first?.Gender == Gender.Female ? firstId : second?.Gender == Gender.Female ? secondId :
                husbandId == firstId ? secondId : firstId;
            if (!string.IsNullOrWhiteSpace(husbandId)) builder.AppendLine($"1 HUSB @{husbandId}@");
            if (!string.IsNullOrWhiteSpace(wifeId) && wifeId != husbandId) builder.AppendLine($"1 WIFE @{wifeId}@");
            if (marriage != null && (marriage.Date.HasValue || !string.IsNullOrWhiteSpace(marriage.Place)))
            {
                builder.AppendLine("1 MARR");
                if (marriage.Date.HasValue) builder.AppendLine($"2 DATE {marriage.Date.Value.ToString("dd MMM yyyy", CultureInfo.InvariantCulture)}");
                if (!string.IsNullOrWhiteSpace(marriage.Place)) builder.AppendLine($"2 PLAC {marriage.Place}");
            }
            foreach (var childId in childIds.Distinct(StringComparer.OrdinalIgnoreCase))
                if (personById.ContainsKey(childId)) builder.AppendLine($"1 CHIL @{childId}@");
            if (!string.IsNullOrWhiteSpace(firstId)) representedParents.Add(firstId);
            if (!string.IsNullOrWhiteSpace(secondId)) representedParents.Add(secondId);
        }

        IEnumerable<string> ChildrenOf(string? firstId, string? secondId) =>
            model.Relationships.Where(link =>
                (link.Type == RelationshipType.Parent && (link.From == firstId || link.From == secondId)) ||
                ((link.Type is RelationshipType.Child or RelationshipType.Son or RelationshipType.Daughter or RelationshipType.BiologicalChild) &&
                 (link.To == firstId || link.To == secondId)))
                .Select(link => link.Type == RelationshipType.Parent ? link.To : link.From);

        foreach (var marriage in model.Marriages)
            WriteFamily(marriage.Person1Id, marriage.Person2Id, marriage,
                ChildrenOf(marriage.Person1Id, marriage.Person2Id));

        var parents = model.Relationships.Where(link => link.Type == RelationshipType.Parent)
            .Select(link => link.From).Distinct(StringComparer.OrdinalIgnoreCase);
        foreach (var parentId in parents.Where(id => !representedParents.Contains(id)))
        {
            var parent = personById.GetValueOrDefault(parentId);
            if (parent == null) continue;
            var childIds = model.Relationships.Where(link => link.Type == RelationshipType.Parent && link.From == parentId)
                .Select(link => link.To);
            WriteFamily(parent.Gender == Gender.Female ? null : parentId,
                parent.Gender == Gender.Female ? parentId : null, null, childIds);
        }
        builder.AppendLine("0 TRLR");
        return builder.ToString();
    }

    private static string ToSvg(ExportModel model, string familyName)
    {
        var width = Math.Max(800, model.People.Count * 180);
        var builder = new StringBuilder($"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{width}\" height=\"220\"><title>{System.Net.WebUtility.HtmlEncode(familyName)} Family Tree</title>");
        for (var index = 0; index < model.People.Count; index++)
        {
            var person = model.People[index];
            var x = 20 + index * 180;
            var name = System.Net.WebUtility.HtmlEncode($"{person.FirstName} {person.LastName}");
            builder.Append($"<rect x=\"{x}\" y=\"80\" width=\"160\" height=\"60\" rx=\"6\" fill=\"#e8f3f0\" stroke=\"#176b62\"/><text x=\"{x + 80}\" y=\"115\" text-anchor=\"middle\" font-family=\"sans-serif\" font-size=\"13\">{name}</text>");
        }
        return builder.Append("</svg>").ToString();
    }

    private static string EscapeCsv(string? value) => $"\"{(value ?? string.Empty).Replace("\"", "\"\"")}\"";

    private static ExportModel ParseJson(string content) => JsonSerializer.Deserialize<ExportModel>(content, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new ExportModel();

    private static ExportModel ParseCsv(string content)
    {
        var model = new ExportModel();
        foreach (var line in content.Split('\n', StringSplitOptions.RemoveEmptyEntries).Skip(1))
        {
            var columns = line.TrimEnd('\r').Split(',');
            if (columns.Length < 4) continue;
            model.People.Add(new ExportPerson { ExternalId = columns[0], FirstName = columns[1].Trim('"'), MiddleName = columns[2].Trim('"'), LastName = columns[3].Trim('"'), Gender = Enum.TryParse(columns.ElementAtOrDefault(4)?.Trim('"'), true, out Gender gender) ? gender : Gender.Other, DateOfBirth = ParseDate(columns.ElementAtOrDefault(5)), DateOfDeath = ParseDate(columns.ElementAtOrDefault(6)) });
        }
        return model;
    }

    private static ExportModel ParseGedcom(string content)
    {
        var model = new ExportModel();
        ExportPerson? current = null;
        GedcomFamily? currentFamily = null;
        var families = new List<GedcomFamily>();
        var currentEvent = string.Empty;

        foreach (var rawLine in content.Split('\n'))
        {
            var line = rawLine.TrimEnd('\r');
            if (line.StartsWith("0 @") && line.EndsWith("@ INDI", StringComparison.Ordinal))
            {
                current = new ExportPerson { ExternalId = line[3..line.IndexOf("@ INDI", StringComparison.Ordinal)] };
                model.People.Add(current);
                currentFamily = null;
                currentEvent = string.Empty;
                continue;
            }

            if (line.StartsWith("0 @") && line.EndsWith("@ FAM", StringComparison.Ordinal))
            {
                current = null;
                currentEvent = string.Empty;
                currentFamily = new GedcomFamily { ExternalId = line[3..line.IndexOf("@ FAM", StringComparison.Ordinal)] };
                families.Add(currentFamily);
                continue;
            }

            if (line.StartsWith("0 ", StringComparison.Ordinal))
            {
                current = null;
                currentFamily = null;
                currentEvent = string.Empty;
                continue;
            }

            if (currentFamily != null)
            {
                if (line.StartsWith("1 HUSB @", StringComparison.Ordinal)) currentFamily.Husband = ReadReference(line);
                else if (line.StartsWith("1 WIFE @", StringComparison.Ordinal)) currentFamily.Wife = ReadReference(line);
                else if (line.StartsWith("1 CHIL @", StringComparison.Ordinal)) currentFamily.Children.Add(ReadReference(line));
                else if (line.StartsWith("1 MARR", StringComparison.Ordinal)) currentEvent = "marriage";
                else if (line.StartsWith("2 DATE ", StringComparison.Ordinal) && currentEvent == "marriage")
                    currentFamily.MarriageDate = ParseGedcomDate(line[7..]);
                else if (line.StartsWith("2 PLAC ", StringComparison.Ordinal) && currentEvent == "marriage")
                    currentFamily.MarriagePlace = line[7..].Trim();
                continue;
            }

            if (current == null) continue;
            if (line.StartsWith("1 NAME ", StringComparison.Ordinal))
            {
                var rawName = line[7..].Trim();
                var surnameStart = rawName.IndexOf('/');
                var surnameEnd = surnameStart >= 0 ? rawName.IndexOf('/', surnameStart + 1) : -1;
                var givenNames = (surnameStart >= 0 ? rawName[..surnameStart] : rawName)
                    .Split(' ', StringSplitOptions.RemoveEmptyEntries);
                current.FirstName = givenNames.ElementAtOrDefault(0) ?? "Imported";
                current.MiddleName = givenNames.Length > 1 ? string.Join(' ', givenNames.Skip(1)) : null;
                current.LastName = surnameStart >= 0 && surnameEnd > surnameStart
                    ? rawName[(surnameStart + 1)..surnameEnd].Trim()
                    : givenNames.Length > 1 ? givenNames[^1] : "Person";
            }
            else if (line.StartsWith("1 SEX ", StringComparison.Ordinal))
                current.Gender = line[6..].Trim().Equals("F", StringComparison.OrdinalIgnoreCase) ? Gender.Female :
                    line[6..].Trim().Equals("M", StringComparison.OrdinalIgnoreCase) ? Gender.Male : Gender.Other;
            else if (line.StartsWith("1 BIRT", StringComparison.Ordinal)) currentEvent = "birth";
            else if (line.StartsWith("1 DEAT", StringComparison.Ordinal)) currentEvent = "death";
            else if (line.StartsWith("2 DATE ", StringComparison.Ordinal))
            {
                var date = ParseGedcomDate(line[7..]);
                if (currentEvent == "birth") current.DateOfBirth = date;
                if (currentEvent == "death") current.DateOfDeath = date;
            }
        }

        var personIds = model.People.Select(person => person.ExternalId).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var family in families)
        {
            var hasHusband = !string.IsNullOrWhiteSpace(family.Husband) && personIds.Contains(family.Husband);
            var hasWife = !string.IsNullOrWhiteSpace(family.Wife) && personIds.Contains(family.Wife);
            if (hasHusband && hasWife)
            {
                model.Relationships.Add(new ExportRelationship { From = family.Husband!, To = family.Wife!, Type = RelationshipType.Spouse });
                model.Relationships.Add(new ExportRelationship { From = family.Wife!, To = family.Husband!, Type = RelationshipType.Spouse });
                model.Marriages.Add(new ExportMarriage
                {
                    Person1Id = family.Husband!,
                    Person2Id = family.Wife!,
                    Date = family.MarriageDate,
                    Place = family.MarriagePlace
                });
            }

            foreach (var child in family.Children.Where(personIds.Contains))
            {
                if (hasHusband)
                    model.Relationships.Add(new ExportRelationship { From = child, To = family.Husband!, Type = RelationshipType.Child });
                if (hasWife)
                    model.Relationships.Add(new ExportRelationship { From = child, To = family.Wife!, Type = RelationshipType.Child });
            }
        }

        return model;
    }

    private static string ReadReference(string line) => line[8..].TrimEnd('@');

    private static DateTime? ParseDate(string? value) => DateTime.TryParse(value?.Trim('"'), CultureInfo.InvariantCulture, DateTimeStyles.None, out var result) ? result : null;
    private static DateTime? ParseGedcomDate(string value)
    {
        var normalized = value.Trim().ToUpperInvariant();
        foreach (var qualifier in new[] { "ABT ", "CAL ", "EST ", "BEF ", "AFT " })
            if (normalized.StartsWith(qualifier, StringComparison.Ordinal)) normalized = normalized[qualifier.Length..].Trim();
        if (DateTime.TryParseExact(normalized,
                new[] { "d MMM yyyy", "dd MMM yyyy", "MMM yyyy", "yyyy" },
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var result))
            return result;
        return null;
    }

    private sealed class ExportModel
    {
        public List<ExportPerson> People { get; set; } = new();
        public List<ExportRelationship> Relationships { get; set; } = new();
        public List<ExportLocation> Locations { get; set; } = new();
        public List<ExportMarriage> Marriages { get; set; } = new();
        public List<ExportEvent> Events { get; set; } = new();
        public List<BackupDocument> Documents { get; set; } = new();
        public List<BackupMedia> Media { get; set; } = new();
    }

    private sealed class BackupDocument
    {
        public Guid Id { get; set; } public string PersonId { get; set; } = string.Empty;
        public string DocumentName { get; set; } = string.Empty; public string DocumentType { get; set; } = string.Empty;
        public string Category { get; set; } = "Other"; public string? ContentType { get; set; }
        public long FileSizeBytes { get; set; } public string? Description { get; set; }
        public Guid DocumentGroupId { get; set; } public int VersionNumber { get; set; } public bool IsCurrent { get; set; }
        public DocumentAccessLevel AccessLevel { get; set; } public DateTime UploadedDate { get; set; }
        [JsonIgnore] public string FilePath { get; set; } = string.Empty;
        public string ArchivePath { get; set; } = string.Empty;
        public string Sha256 { get; set; } = string.Empty;
        public long ArchiveFileSizeBytes { get; set; }
    }

    private sealed class BackupMedia
    {
        public Guid Id { get; set; } public string? PersonId { get; set; } public string FileName { get; set; } = string.Empty;
        public MediaType MediaType { get; set; } [JsonIgnore] public string FilePath { get; set; } = string.Empty;
        [JsonIgnore] public string? ThumbnailPath { get; set; } public long FileSizeBytes { get; set; }
        public string? Description { get; set; } public string? AlbumName { get; set; }
        public DateTime? CapturedDate { get; set; } public string? LocationName { get; set; }
        public string? Tags { get; set; } public string? UploadedBy { get; set; } public DateTime UploadedDate { get; set; }
        public string ArchivePath { get; set; } = string.Empty; public string? ThumbnailArchivePath { get; set; }
        public string Sha256 { get; set; } = string.Empty; public string ThumbnailSha256 { get; set; } = string.Empty;
        public long ArchiveFileSizeBytes { get; set; }
        public long ThumbnailFileSizeBytes { get; set; }
        public string? ContentType { get; set; }
    }

    private sealed class ExportPerson
    {
        public string ExternalId { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string? MiddleName { get; set; }
        public string LastName { get; set; } = string.Empty;
        public Gender Gender { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public DateTime? DateOfDeath { get; set; }
    }

    private sealed class ExportRelationship { public string From { get; set; } = string.Empty; public string To { get; set; } = string.Empty; public RelationshipType Type { get; set; } }
    private sealed class ExportLocation { public string? PersonId { get; set; } public string Name { get; set; } = string.Empty; public string? Country { get; set; } public string? State { get; set; } public string? City { get; set; } public string? Village { get; set; } public double? Latitude { get; set; } public double? Longitude { get; set; } }
    private sealed class ExportMarriage { public string Person1Id { get; set; } = string.Empty; public string Person2Id { get; set; } = string.Empty; public DateTime? Date { get; set; } public string? Place { get; set; } }
    private sealed class ExportEvent { public string? PersonId { get; set; } public EventType Type { get; set; } public DateTime Date { get; set; } public string Title { get; set; } = string.Empty; public string? Location { get; set; } public string? Description { get; set; } }
    private sealed class GedcomFamily
    {
        public string ExternalId { get; set; } = string.Empty;
        public string? Husband { get; set; }
        public string? Wife { get; set; }
        public DateTime? MarriageDate { get; set; }
        public string? MarriagePlace { get; set; }
        public List<string> Children { get; set; } = new();
    }
}
