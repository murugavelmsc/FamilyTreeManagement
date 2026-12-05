using System.Linq.Expressions;
using FamilyTree.Application.Interfaces;
using FamilyTree.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FamilyTree.Infrastructure.Services;

public sealed class SqlServerFullTextSearchService : IFullTextSearchService
{
    public Expression<Func<Person, bool>> BuildPersonPredicate(string searchCondition) =>
        person =>
            EF.Functions.Contains(person.FirstName, searchCondition) ||
            EF.Functions.Contains(person.MiddleName!, searchCondition) ||
            EF.Functions.Contains(person.LastName, searchCondition) ||
            EF.Functions.Contains(person.Biography!, searchCondition) ||
            EF.Functions.Contains(person.Occupation!, searchCondition) ||
            EF.Functions.Contains(person.Education!, searchCondition);
}
