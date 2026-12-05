using Asp.Versioning;
using FamilyTree.API.Services;
using FamilyTree.Application.Commands;
using FamilyTree.Application.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FamilyTree.Application.Interfaces;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Processing;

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
        IFormFile file,
        [FromServices] IBlobStorageService blobStorage,
        CancellationToken cancellationToken)
    {
        if (file.Length == 0)
            return BadRequest("A media file is required.");

        var fileName = Path.GetFileName(file.FileName);
        if (string.IsNullOrWhiteSpace(fileName))
            return BadRequest("The media file name is invalid.");

        await using var originalStream = file.OpenReadStream();
        var filePath = await blobStorage.UploadAsync(originalStream, fileName, file.ContentType, cancellationToken);
        string? thumbnailPath = null;

        if (file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                await using var imageStream = file.OpenReadStream();
                using var image = await Image.LoadAsync(imageStream, cancellationToken);
                image.Mutate(context => context.Resize(new ResizeOptions
                {
                    Size = new Size(320, 320),
                    Mode = ResizeMode.Max
                }));

                await using var thumbnailStream = new MemoryStream();
                await image.SaveAsJpegAsync(thumbnailStream, new JpegEncoder { Quality = 80 }, cancellationToken);
                thumbnailStream.Position = 0;
                thumbnailPath = await blobStorage.UploadAsync(thumbnailStream, $"thumb-{fileName}.jpg", "image/jpeg", cancellationToken);
            }
            catch (UnknownImageFormatException)
            {
                return BadRequest("The uploaded image format is not supported.");
            }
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
