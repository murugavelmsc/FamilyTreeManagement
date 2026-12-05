using System.Linq.Expressions;
using FamilyTree.Domain.Entities;

namespace FamilyTree.Application.Interfaces;

public interface IFullTextSearchService
{
    Expression<Func<Person, bool>> BuildPersonPredicate(string searchCondition);
}
