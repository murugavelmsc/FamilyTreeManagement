using Asp.Versioning;
using FamilyTree.API.Services;
using FamilyTree.Application.Commands;
using FamilyTree.Application.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FamilyTree.Application.Interfaces;
using ImageMagick;

namespace FamilyTree.API.Controllers;

[ApiController]
[Route("api/v{version:apiVersion}/[controller]")]
[ApiVersion("1.0")]
[Authorize]
[ServiceFilter(typeof(FamilyAccessFilter))]
public class MediaController : ControllerBase
{
    private readonly IMediator _mediator;

    public MediaController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var result = await _mediator.Send(new GetMediaByIdQuery { Id = id });
        return result == null ? NotFound() : Ok(result);
    }

    [HttpGet("family/{familyId:guid}")]
    public async Task<IActionResult> GetByFamily(Guid familyId, [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20)
    {
        return Ok(await _mediator.Send(new GetMediaByFamilyQuery
        {
            FamilyId = familyId,
            PageNumber = pageNumber,
            PageSize = pageSize
        }));
    }

    [HttpGet("person/{personId:guid}")]
    public async Task<IActionResult> GetByPerson(Guid personId)
    {
        return Ok(await _mediator.Send(new GetMediaByPersonQuery { PersonId = personId }));
    }

    [HttpGet("family/{familyId:guid}/type/{mediaType}")]
    public async Task<IActionResult> GetByType(Guid familyId, FamilyTree.Domain.Enums.MediaType mediaType)
    {
        return Ok(await _mediator.Send(new GetMediaByTypeQuery { FamilyId = familyId, MediaType = mediaType }));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateMediaCommand command)
    {
        var result = await _mediator.Send(command);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpPost("upload")]
    [RequestSizeLimit(50_000_000)]
    public async Task<IActionResult> Upload(
        [FromForm] Guid familyId,
        [FromForm] Guid? personId,
        [FromForm] FamilyTree.Domain.Enums.MediaType mediaType,
        [FromForm] string? description,
        [FromForm] string? albumName,
        [FromForm] DateTime? capturedDate,
        [FromForm] string? locationName,
        [FromForm] string? tags,
        IFormFile file,
        [FromServices] IBlobStorageService blobStorage,
        [FromServices] IFileScanner fileScanner,
        CancellationToken cancellationToken)
    {
        if (file == null || file.Length == 0)
            return BadRequest("A media file is required.");
        if (file.Length > 50_000_000)
            return BadRequest("Media files cannot exceed 50 MB.");

        await using (var scanStream = file.OpenReadStream())
        {
            var scan = await fileScanner.ScanAsync(scanStream, cancellationToken);
            if (!scan.IsClean)
                return BadRequest($"The uploaded media was rejected by malware scanning: {scan.ThreatName ?? "malware detected"}.");
        }

        var fileName = Path.GetFileName(file.FileName);
        if (string.IsNullOrWhiteSpace(fileName))
            return BadRequest("The media file name is invalid.");

        // Do not trust the browser-supplied MIME type or file extension.
        // Decode images before storing them; permit only explicitly supported image formats.
        var isImage = file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase);
        string? thumbnailPath = null;
        string filePath;

        if (isImage)
        {
            try
            {
                await using var imageStream = file.OpenReadStream();
                using var image = new MagickImage(imageStream);

                if (image.Width > 12000 || image.Height > 12000)
                    return BadRequest("Image dimensions cannot exceed 12,000 by 12,000 pixels.");

                // Normalize EXIF orientation and store a JPEG independent of the client extension.
                image.AutoOrient();
                image.Format = MagickFormat.Jpeg;
                image.Quality = 90;

                await using var normalizedStream = new MemoryStream();
                image.Write(normalizedStream);
                normalizedStream.Position = 0;
                filePath = await blobStorage.UploadAsync(normalizedStream, $"{Guid.NewGuid():N}.jpg", "image/jpeg", cancellationToken);

                // Generate a separate thumbnail without degrading the stored full-resolution image.
                using var thumbnail = new MagickImage(image);
                thumbnail.Resize(new MagickGeometry(320, 320));
                thumbnail.Format = MagickFormat.Jpeg;
                thumbnail.Quality = 80;

                await using var thumbnailStream = new MemoryStream();
                thumbnail.Write(thumbnailStream);
                thumbnailStream.Position = 0;
                thumbnailPath = await blobStorage.UploadAsync(thumbnailStream, $"thumb-{Guid.NewGuid():N}.jpg", "image/jpeg", cancellationToken);
            }
            catch (MagickException)
            {
                return BadRequest("The uploaded image content is not a supported or valid image format.");
            }
        }
        else
        {
            var allowedContentTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "application/pdf", "video/mp4", "video/webm", "audio/mpeg", "audio/mp4", "audio/wav"
            };
            if (!allowedContentTypes.Contains(file.ContentType))
                return BadRequest("This media file type is not allowed.");

            await using var originalStream = file.OpenReadStream();
            filePath = await blobStorage.UploadAsync(originalStream, $"{Guid.NewGuid():N}{Path.GetExtension(fileName)}", file.ContentType, cancellationToken);
        }

        var result = await _mediator.Send(new CreateMediaCommand
        {
            FamilyId = familyId,
            PersonId = personId,
            FileName = fileName,
            MediaType = mediaType,
            FilePath = filePath,
            ThumbnailPath = thumbnailPath,
            FileSizeBytes = file.Length,
            Description = description,
            AlbumName = albumName,
            CapturedDate = capturedDate,
            LocationName = locationName,
            Tags = tags,
            UploadedBy = User.Identity?.Name
        }, cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateMediaCommand command)
    {
        command.Id = id;
        return Ok(await _mediator.Send(command));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        return Ok(await _mediator.Send(new DeleteMediaCommand { Id = id }));
    }
}
