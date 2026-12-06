using Asp.Versioning;
using FamilyTree.API.Services;
using FamilyTree.Application.Commands;
using FamilyTree.Application.DTOs;
using FamilyTree.Application.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FamilyTree.Application.Interfaces;

namespace FamilyTree.API.Controllers;

[Route("api/v{version:apiVersion}/[controller]")]
[ApiController]
[Authorize]
[ServiceFilter(typeof(FamilyAccessFilter))]
[ApiVersion("1.0")]
public class DocumentsController : ControllerBase
{
    private readonly IMediator _mediator;

    public DocumentsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost]
    public async Task<IActionResult> CreateDocument([FromBody] CreateDocumentDto dto)
    {
        var result = await _mediator.Send(new CreateDocumentCommand
        {
            PersonId = dto.PersonId,
            DocumentName = dto.DocumentName,
            DocumentType = dto.DocumentType,
            FilePath = dto.FilePath,
            Description = dto.Description,
            Category = dto.Category,
            AccessLevel = dto.AccessLevel
        });

        return CreatedAtAction(nameof(GetDocument), new { id = result.Id, version = "1.0" }, result);
    }

    [HttpPost("upload")]
    [RequestSizeLimit(20_000_000)]
    public async Task<IActionResult> UploadDocument([FromForm] UploadDocumentDto dto, IFormFile file)
    {
        if (file == null || file.Length == 0)
            return BadRequest("A document file is required.");

        await using var stream = file.OpenReadStream();
        using var memory = new MemoryStream();
        await stream.CopyToAsync(memory);

        var result = await _mediator.Send(new UploadPersonDocumentCommand
        {
            PersonId = dto.PersonId,
            FileName = string.IsNullOrWhiteSpace(dto.DocumentName) ? file.FileName : dto.DocumentName,
            ContentType = string.IsNullOrWhiteSpace(dto.DocumentType) ? file.ContentType : dto.DocumentType,
            Content = memory.ToArray(),
            Description = dto.Description,
            Category = dto.Category,
            VersionOfDocumentId = dto.VersionOfDocumentId,
            AccessLevel = dto.AccessLevel
        });

        return Ok(result);
    }

    [HttpGet("{id}/versions")]
    public async Task<IActionResult> GetVersions(Guid id)
    {
        var document = await _mediator.Send(new GetDocumentByIdQuery { Id = id });
        if (document == null)
            return NotFound();
        return Ok(await _mediator.Send(new GetDocumentVersionsQuery { DocumentId = id }));
    }

    [HttpGet("{id}/preview")]
    public async Task<IActionResult> Preview(Guid id, [FromServices] IBlobStorageService blobStorage, CancellationToken cancellationToken)
    {
        var document = await _mediator.Send(new GetDocumentByIdQuery { Id = id }, cancellationToken);
        if (document == null)
            return NotFound();
        var stream = await blobStorage.DownloadAsync(document.FilePath, cancellationToken);
        return stream == null ? NotFound() : File(stream, document.ContentType ?? document.DocumentType);
    }

    [HttpGet("{id}/download")]
    public async Task<IActionResult> Download(Guid id, [FromServices] IBlobStorageService blobStorage, CancellationToken cancellationToken)
    {
        var document = await _mediator.Send(new GetDocumentByIdQuery { Id = id }, cancellationToken);
        if (document == null)
            return NotFound();
        var stream = await blobStorage.DownloadAsync(document.FilePath, cancellationToken);
        return stream == null ? NotFound() : File(stream, document.ContentType ?? document.DocumentType, document.DocumentName);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetDocument(Guid id)
    {
        var result = await _mediator.Send(new GetDocumentByIdQuery { Id = id });
        if (result == null)
            return NotFound();
        return Ok(result);
    }

    [HttpGet]
    public async Task<IActionResult> GetAllDocuments(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] Guid? personId = null,
        [FromQuery] string? search = null)
    {
        var result = await _mediator.Send(new GetAllDocumentsQuery
        {
            PageNumber = pageNumber,
            PageSize = pageSize,
            PersonId = personId,
            Search = search
        });
        return Ok(result);
    }

    [HttpGet("person/{personId}")]
    public async Task<IActionResult> GetDocumentsByPerson(Guid personId)
    {
        var result = await _mediator.Send(new GetDocumentsByPersonQuery { PersonId = personId });
        return Ok(result);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateDocument(Guid id, [FromBody] UpdateDocumentDto dto)
    {
        var result = await _mediator.Send(new UpdateDocumentCommand
        {
            Id = id,
            DocumentName = dto.DocumentName,
            DocumentType = dto.DocumentType,
            Description = dto.Description,
            Category = dto.Category,
            AccessLevel = dto.AccessLevel
        });

        return Ok(result);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteDocument(Guid id)
    {
        var result = await _mediator.Send(new DeleteDocumentCommand { Id = id });
        return Ok(new { success = result });
    }
}
