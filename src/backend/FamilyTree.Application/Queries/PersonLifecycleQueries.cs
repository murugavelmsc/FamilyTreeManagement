using FamilyTree.Application.DTOs;
using FamilyTree.Application.Rules;
using FamilyTree.Domain.Interfaces;
using MediatR;

namespace FamilyTree.Application.Queries;

public class CheckPersonLifecycleQuery : IRequest<PersonLifecycleCheckDto>
{
    public Guid FamilyId { get; set; }
    public Guid? PersonId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string? LastName { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public FamilyTree.Domain.Enums.DatePrecision DateOfBirthPrecision { get; set; }
    public DateTime? DateOfDeath { get; set; }
    public FamilyTree.Domain.Enums.DatePrecision DateOfDeathPrecision { get; set; }
    public bool IsDeceased { get; set; }
}

public class CheckPersonLifecycleQueryHandler : IRequestHandler<CheckPersonLifecycleQuery, PersonLifecycleCheckDto>
{
    private readonly IUnitOfWork _unitOfWork;

    public CheckPersonLifecycleQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<PersonLifecycleCheckDto> Handle(CheckPersonLifecycleQuery request, CancellationToken cancellationToken)
    {
        if (request.FamilyId == Guid.Empty || string.IsNullOrWhiteSpace(request.FirstName))
            throw new InvalidOperationException("Family ID and first name are required for a lifecycle check.");

        var result = new PersonLifecycleCheckDto
        {
            PossibleDuplicateCount = await PersonLifecycleRules.FindDuplicateCountAsync(
                _unitOfWork,
                request.FamilyId,
                request.FirstName,
                request.LastName,
                request.DateOfBirth,
                request.DateOfBirthPrecision,
                request.PersonId,
                cancellationToken)
        };

        if ((!request.IsDeceased || request.DateOfDeath.HasValue) &&
            PersonLifecycleRules.LifespanExceeds120Years(
                request.DateOfBirth,
                request.DateOfBirthPrecision,
                request.DateOfDeath,
                request.DateOfDeathPrecision))
            result.Warnings.Add("The calculated age exceeds 120 years. Please verify the birth date.");

        return result;
    }
}
