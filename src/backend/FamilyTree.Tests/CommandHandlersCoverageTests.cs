using AutoMapper;
using FamilyTree.Application.Commands;
using FamilyTree.Application.Handlers.Commands;
using FamilyTree.Application.Interfaces;
using FamilyTree.Application.Mappings;
using FamilyTree.Domain.Entities;
using FamilyTree.Domain.Enums;
using FamilyTree.Infrastructure.Data;
using FamilyTree.Infrastructure.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FamilyTree.Tests;

public class CommandHandlersCoverageTests
{
    [Fact]
    public async Task CommandHandlers_ShouldCreateUpdateAndSoftDeleteEntities()
    {
        var options = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new FamilyTreeDbContext(options);
        using var unitOfWork = new UnitOfWork(context);
        var mapper = new Mapper(new MapperConfiguration(cfg => cfg.AddProfile<MappingProfile>()));
        var currentUser = new LifecycleTestCurrentUser(Guid.NewGuid());

        var createFamily = new CreateFamilyCommandHandler(unitOfWork, mapper, currentUser);
        var family = await createFamily.Handle(new CreateFamilyCommand { FamilyName = "Coverage Family" }, CancellationToken.None);

        var updateFamily = new UpdateFamilyCommandHandler(unitOfWork, mapper);
        var updatedFamily = await updateFamily.Handle(new UpdateFamilyCommand { Id = family.Id, FamilyName = "Coverage Family Updated" }, CancellationToken.None);
        updatedFamily.FamilyName.Should().Contain("Updated");

        var createPerson = new CreatePersonCommandHandler(unitOfWork, mapper);
        var person = await createPerson.Handle(new CreatePersonCommand
        {
            FamilyId = family.Id,
            FirstName = "P1",
            LastName = "Coverage",
            Gender = Gender.Male,
            IsAlive = true
        }, CancellationToken.None);

        var updatePerson = new UpdatePersonCommandHandler(unitOfWork, mapper);
        var updatedPerson = await updatePerson.Handle(new UpdatePersonCommand
        {
            Id = person.Id,
            FirstName = "P2",
            LastName = "Coverage",
            Gender = Gender.Male,
            IsAlive = true
        }, CancellationToken.None);
        updatedPerson.FirstName.Should().Be("P2");

        var createAddress = new CreateAddressCommandHandler(unitOfWork, mapper);
        var address = await createAddress.Handle(new CreateAddressCommand
        {
            PersonId = person.Id,
            AddressLine1 = "Line1",
            City = "City",
            State = "State",
            Country = "Country",
            PostalCode = "1000"
        }, CancellationToken.None);

        var updateAddress = new UpdateAddressCommandHandler(unitOfWork, mapper);
        var updatedAddress = await updateAddress.Handle(new UpdateAddressCommand
        {
            Id = address.Id,
            AddressLine1 = "Line2",
            City = "City",
            State = "State",
            Country = "Country",
            PostalCode = "1001"
        }, CancellationToken.None);
        updatedAddress.AddressLine1.Should().Be("Line2");

        var secondPerson = new Person { Id = Guid.NewGuid(), FamilyId = family.Id, FirstName = "P3", LastName = "Coverage", Gender = Gender.Female, IsAlive = true };
        context.Persons.Add(secondPerson);
        await context.SaveChangesAsync();

        var createRel = new CreateRelationshipCommandHandler(unitOfWork, mapper);
        var relationship = await createRel.Handle(new CreateRelationshipCommand
        {
            PersonId = person.Id,
            RelatedPersonId = secondPerson.Id,
            RelationshipType = RelationshipType.Brother
        }, CancellationToken.None);

        var updateRel = new UpdateRelationshipCommandHandler(unitOfWork, mapper);
        var updatedRel = await updateRel.Handle(new UpdateRelationshipCommand
        {
            Id = relationship.Id,
            RelationshipType = RelationshipType.Sister
        }, CancellationToken.None);
        updatedRel.RelationshipType.Should().Be(RelationshipType.Sibling);
        updatedRel.Category.Should().Be(RelationshipCategory.Sibling);

        var createDoc = new CreateDocumentCommandHandler(unitOfWork, mapper);
        var doc = await createDoc.Handle(new CreateDocumentCommand
        {
            PersonId = person.Id,
            DocumentName = "CoverageDoc",
            DocumentType = "application/pdf",
            FilePath = "https://blob/doc"
        }, CancellationToken.None);

        doc.DocumentName.Should().Be("CoverageDoc");

        var deleteRel = new DeleteRelationshipCommandHandler(unitOfWork);
        var deleteAddress = new DeleteAddressCommandHandler(unitOfWork);
        var deletePerson = new DeletePersonCommandHandler(
            unitOfWork,
            currentUserService: currentUser,
            familyAccessService: new LifecycleTestFamilyAccess());
        var deleteFamily = new DeleteFamilyCommandHandler(unitOfWork, currentUserService: currentUser);

        (await deleteRel.Handle(new DeleteRelationshipCommand { Id = relationship.Id }, CancellationToken.None)).Should().BeTrue();
        (await deleteAddress.Handle(new DeleteAddressCommand { Id = address.Id }, CancellationToken.None)).Should().BeTrue();
        (await deletePerson.Handle(new DeletePersonCommand { Id = person.Id }, CancellationToken.None)).Should().BeTrue();
        (await deleteFamily.Handle(new DeleteFamilyCommand { Id = family.Id }, CancellationToken.None)).Should().BeTrue();
    }

    [Fact]
    public async Task CreateRelationshipCommandHandler_ShouldRejectParentChildCycles()
    {
        var options = new DbContextOptionsBuilder<FamilyTreeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new FamilyTreeDbContext(options);
        using var unitOfWork = new UnitOfWork(context);
        var mapper = new Mapper(new MapperConfiguration(cfg => cfg.AddProfile<MappingProfile>()));

        var family = new Family { Id = Guid.NewGuid(), FamilyName = "Cycle Family", CreatedDate = DateTime.UtcNow };
        var parent = new Person { Id = Guid.NewGuid(), FamilyId = family.Id, FirstName = "Parent", LastName = "Test", Gender = Gender.Male, IsAlive = true };
        var child = new Person { Id = Guid.NewGuid(), FamilyId = family.Id, FirstName = "Child", LastName = "Test", Gender = Gender.Female, IsAlive = true };

        context.Families.Add(family);
        context.Persons.AddRange(parent, child);
        await context.SaveChangesAsync();

        var createRel = new CreateRelationshipCommandHandler(unitOfWork, mapper);

        var first = await createRel.Handle(new CreateRelationshipCommand
        {
            PersonId = parent.Id,
            RelatedPersonId = child.Id,
            RelationshipType = RelationshipType.Parent
        }, CancellationToken.None);

        var cycle = () => createRel.Handle(new CreateRelationshipCommand
        {
            PersonId = child.Id,
            RelatedPersonId = parent.Id,
            RelationshipType = RelationshipType.Parent
        }, CancellationToken.None);

        first.RelationshipType.Should().Be(RelationshipType.Parent);
        await cycle.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("This parent-child link would create a family-tree cycle.");
        context.Relationships.Count().Should().Be(1);
    }

    private sealed class LifecycleTestCurrentUser : ICurrentUserService
    {
        public LifecycleTestCurrentUser(Guid userId) => UserId = userId.ToString();

        public string UserId { get; }
        public string Email => "lifecycle-test@example.com";
    }

    private sealed class LifecycleTestFamilyAccess : IFamilyAccessService
    {
        public Task<FamilyAccessLevel?> GetAccessLevelAsync(Guid familyId, Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult<FamilyAccessLevel?>(FamilyAccessLevel.FamilyOwner);
    }
}
