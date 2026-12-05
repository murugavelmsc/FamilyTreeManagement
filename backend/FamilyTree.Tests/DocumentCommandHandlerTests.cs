using AutoMapper;
using FamilyTree.Application.Commands;
using FamilyTree.Application.Handlers.Commands;
using FamilyTree.Application.Interfaces;
using FamilyTree.Application.Mappings;
using FamilyTree.Domain.Entities;
using FamilyTree.Infrastructure.Data;
using FamilyTree.Infrastructure.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FamilyTree.Tests;

public class DocumentCommandHandlerTests
{
    [Fact]
    public async Task UploadDocument_ShouldPersistBlobUrlAndMetadata()
    {
        var dbOptions = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new FamilyTreeDbContext(dbOptions);
        using var unitOfWork = new UnitOfWork(context);
        var mapper = new Mapper(new MapperConfiguration(cfg => cfg.AddProfile<MappingProfile>()));

        var person = new Person { Id = Guid.NewGuid(), FamilyId = Guid.NewGuid(), FirstName = "Doc", LastName = "Owner", IsAlive = true };
        context.Persons.Add(person);
        await context.SaveChangesAsync();

        var handler = new UploadPersonDocumentCommandHandler(unitOfWork, mapper, new FakeBlobStorageService(), new CleanFileScanner());

        var result = await handler.Handle(new UploadPersonDocumentCommand
        {
            PersonId = person.Id,
            FileName = "birth-certificate.pdf",
            ContentType = "application/pdf",
            Content = [1, 2, 3]
        }, CancellationToken.None);

        result.PersonId.Should().Be(person.Id);
        result.FilePath.Should().Contain("https://blob.test/");
    }

    [Fact]
    public async Task Update_And_Delete_Document_ShouldMarkDeleted()
    {
        var dbOptions = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new FamilyTreeDbContext(dbOptions);
        using var unitOfWork = new UnitOfWork(context);
        var mapper = new Mapper(new MapperConfiguration(cfg => cfg.AddProfile<MappingProfile>()));

        var document = new Document
        {
            Id = Guid.NewGuid(),
            PersonId = Guid.NewGuid(),
            DocumentName = "Old",
            DocumentType = "text/plain",
            FilePath = "https://blob.test/old",
            UploadedDate = DateTime.UtcNow
        };

        context.Documents.Add(document);
        await context.SaveChangesAsync();

        var update = new UpdateDocumentCommandHandler(unitOfWork, mapper);
        var updated = await update.Handle(new UpdateDocumentCommand
        {
            Id = document.Id,
            DocumentName = "New",
            DocumentType = "application/pdf"
        }, CancellationToken.None);

        updated.DocumentName.Should().Be("New");

        var delete = new DeleteDocumentCommandHandler(unitOfWork);
        var deleted = await delete.Handle(new DeleteDocumentCommand { Id = document.Id }, CancellationToken.None);

        deleted.Should().BeTrue();
    }

    private sealed class CleanFileScanner : IFileScanner
    {
        public Task<FileScanResult> ScanAsync(Stream content, CancellationToken cancellationToken = default) =>
            Task.FromResult(new FileScanResult(true));
    }

    private class FakeBlobStorageService : IBlobStorageService
    {
        public Task<string> UploadAsync(Stream stream, string fileName, string contentType, CancellationToken cancellationToken = default)
        {
            return Task.FromResult($"https://blob.test/{fileName}");
        }

        public Task DeleteAsync(string fileUrl, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
