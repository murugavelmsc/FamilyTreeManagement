using System.Linq.Expressions;
using FamilyTree.Domain.Entities;
using FamilyTree.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FamilyTree.Application.Handlers.Commands;

internal static class PersonLifecycleDeletion
{
    public static async Task DeletePersonRecordsAsync(
        IUnitOfWork unitOfWork,
        Person person,
        Guid batchId,
        CancellationToken cancellationToken)
    {
        person.IsDeleted = true;
        person.DeletionBatchId = batchId;
        person.UpdatedDate = DateTime.UtcNow;

        await DeleteWhereAsync<PersonRelationship>(
            unitOfWork,
            relationship => relationship.PersonId == person.Id || relationship.RelatedPersonId == person.Id,
            batchId,
            cancellationToken);
        await DeleteWhereAsync<Marriage>(
            unitOfWork,
            marriage => marriage.Person1Id == person.Id || marriage.Person2Id == person.Id,
            batchId,
            cancellationToken);
        await DeleteWhereAsync<FamilyEvent>(
            unitOfWork,
            familyEvent => familyEvent.PersonId == person.Id,
            batchId,
            cancellationToken);
        await DeleteWhereAsync<PersonFamilyMembership>(
            unitOfWork,
            membership => membership.PersonId == person.Id,
            batchId,
            cancellationToken);
        await DeleteWhereAsync<PersonName>(
            unitOfWork,
            name => name.PersonId == person.Id,
            batchId,
            cancellationToken);
        await DeleteWhereAsync<Address>(
            unitOfWork,
            address => address.PersonId == person.Id,
            batchId,
            cancellationToken);
        await DeleteWhereAsync<Document>(
            unitOfWork,
            document => document.PersonId == person.Id,
            batchId,
            cancellationToken);
        await DeleteWhereAsync<Location>(
            unitOfWork,
            location => location.PersonId == person.Id,
            batchId,
            cancellationToken);
        await DeleteWhereAsync<Media>(
            unitOfWork,
            media => media.PersonId == person.Id,
            batchId,
            cancellationToken);
    }

    public static async Task DeleteWhereAsync<T>(
        IUnitOfWork unitOfWork,
        Expression<Func<T, bool>> predicate,
        Guid batchId,
        CancellationToken cancellationToken) where T : BaseEntity
    {
        var records = await unitOfWork.Repository<T>().GetQueryable()
            .Where(predicate)
            .ToListAsync(cancellationToken);

        foreach (var record in records)
        {
            record.IsDeleted = true;
            record.DeletionBatchId = batchId;
            record.UpdatedDate = DateTime.UtcNow;
        }
    }

    public static async Task RestoreBatchAsync(
        IUnitOfWork unitOfWork,
        Guid batchId,
        CancellationToken cancellationToken)
    {
        await RestoreTypeAsync<Family>(unitOfWork, batchId, cancellationToken);
        await RestoreTypeAsync<Person>(unitOfWork, batchId, cancellationToken);
        await RestoreTypeAsync<PersonRelationship>(unitOfWork, batchId, cancellationToken);
        await RestoreTypeAsync<Marriage>(unitOfWork, batchId, cancellationToken);
        await RestoreTypeAsync<FamilyEvent>(unitOfWork, batchId, cancellationToken);
        await RestoreTypeAsync<PersonFamilyMembership>(unitOfWork, batchId, cancellationToken);
        await RestoreTypeAsync<PersonName>(unitOfWork, batchId, cancellationToken);
        await RestoreTypeAsync<Address>(unitOfWork, batchId, cancellationToken);
        await RestoreTypeAsync<Document>(unitOfWork, batchId, cancellationToken);
        await RestoreTypeAsync<Location>(unitOfWork, batchId, cancellationToken);
        await RestoreTypeAsync<Media>(unitOfWork, batchId, cancellationToken);
        await RestoreTypeAsync<FamilySharing>(unitOfWork, batchId, cancellationToken);
    }

    private static async Task RestoreTypeAsync<T>(
        IUnitOfWork unitOfWork,
        Guid batchId,
        CancellationToken cancellationToken) where T : BaseEntity
    {
        var records = await unitOfWork.Repository<T>().GetQueryable().IgnoreQueryFilters()
            .Where(record => record.IsDeleted && record.DeletionBatchId == batchId)
            .ToListAsync(cancellationToken);

        foreach (var record in records)
        {
            record.IsDeleted = false;
            record.DeletionBatchId = null;
            record.UpdatedDate = DateTime.UtcNow;
        }
    }
}
