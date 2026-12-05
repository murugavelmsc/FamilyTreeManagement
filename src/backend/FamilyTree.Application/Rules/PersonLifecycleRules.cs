using FamilyTree.Application.DTOs;
using FamilyTree.Domain.Entities;
using FamilyTree.Domain.Enums;
using FamilyTree.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FamilyTree.Application.Rules;

public static class PersonLifecycleRules
{
    public static bool IsFuture(DateTime? date, DatePrecision precision, DateTime? asOf = null)
    {
        if (!date.HasValue || precision == DatePrecision.Unknown)
            return false;

        var value = date.Value;
        var today = (asOf ?? DateTime.UtcNow).Date;
        return EffectivePrecision(precision) switch
        {
            DatePrecision.Exact => value.Date > today,
            DatePrecision.MonthYear => value.Year > today.Year ||
                                       (value.Year == today.Year && value.Month > today.Month),
            _ => value.Year > today.Year
        };
    }

    public static bool DeathPrecedesBirth(
        DateTime? birthDate,
        DatePrecision birthPrecision,
        DateTime? deathDate,
        DatePrecision deathPrecision)
    {
        if (!birthDate.HasValue || !deathDate.HasValue ||
            birthPrecision == DatePrecision.Unknown || deathPrecision == DatePrecision.Unknown)
            return false;

        var precision = LessPrecise(EffectivePrecision(birthPrecision), EffectivePrecision(deathPrecision));
        var birth = birthDate.Value;
        var death = deathDate.Value;
        return precision switch
        {
            DatePrecision.Exact => death.Date < birth.Date,
            DatePrecision.MonthYear => death.Year < birth.Year ||
                                       (death.Year == birth.Year && death.Month < birth.Month),
            _ => death.Year < birth.Year
        };
    }

    public static bool LifespanExceeds120Years(
        DateTime? birthDate,
        DatePrecision birthPrecision,
        DateTime? deathDate,
        DatePrecision deathPrecision,
        DateTime? asOf = null)
    {
        if (!birthDate.HasValue || birthPrecision == DatePrecision.Unknown)
            return false;

        var endDate = deathDate ?? (asOf ?? DateTime.UtcNow).Date;
        var endPrecision = deathDate.HasValue ? deathPrecision : DatePrecision.Exact;
        if (endPrecision == DatePrecision.Unknown)
            return false;

        var precision = LessPrecise(EffectivePrecision(birthPrecision), EffectivePrecision(endPrecision));
        var years = endDate.Year - birthDate.Value.Year;
        if (precision == DatePrecision.Exact)
            return endDate.Date > birthDate.Value.Date.AddYears(120);
        if (precision == DatePrecision.MonthYear)
            return years > 120 || (years == 120 && endDate.Month > birthDate.Value.Month);
        return years > 120;
    }

    public static async Task<int> FindDuplicateCountAsync(
        IUnitOfWork unitOfWork,
        Guid familyId,
        string firstName,
        string? lastName,
        DateTime? dateOfBirth,
        DatePrecision dateOfBirthPrecision,
        Guid? excludePersonId = null,
        CancellationToken cancellationToken = default)
    {
        if (!dateOfBirth.HasValue || dateOfBirthPrecision == DatePrecision.Unknown)
            return 0;

        var normalizedFirstName = firstName.Trim().ToUpper();
        var normalizedLastName = (lastName ?? string.Empty).Trim().ToUpper();
        var candidates = await unitOfWork.Repository<Person>().GetQueryable()
            .Where(person => person.FamilyId == familyId &&
                             person.Id != excludePersonId &&
                             person.FirstName.Trim().ToUpper() == normalizedFirstName &&
                             person.LastName.Trim().ToUpper() == normalizedLastName &&
                             person.DateOfBirth.HasValue)
            .ToListAsync(cancellationToken);

        return candidates.Count(person => DatesMatch(
                person.DateOfBirth!.Value,
                person.DateOfBirthPrecision,
                dateOfBirth.Value,
                dateOfBirthPrecision));
    }

    private static bool DatesMatch(
        DateTime first,
        DatePrecision firstPrecision,
        DateTime second,
        DatePrecision secondPrecision)
    {
        if (firstPrecision == DatePrecision.Unknown || secondPrecision == DatePrecision.Unknown)
            return false;

        return LessPrecise(EffectivePrecision(firstPrecision), EffectivePrecision(secondPrecision)) switch
        {
            DatePrecision.Exact => first.Date == second.Date,
            DatePrecision.MonthYear => first.Year == second.Year && first.Month == second.Month,
            _ => first.Year == second.Year
        };
    }

    private static DatePrecision EffectivePrecision(DatePrecision precision) =>
        precision == DatePrecision.Approximate ? DatePrecision.YearOnly : precision;

    private static DatePrecision LessPrecise(DatePrecision first, DatePrecision second) =>
        (DatePrecision)Math.Max((int)first, (int)second);
}

public sealed class PossibleDuplicatePersonException : InvalidOperationException
{
    public PossibleDuplicatePersonException(int duplicateCount)
        : base("A person with the same name and birth date already exists in this family.")
    {
        DuplicateCount = duplicateCount;
    }

    public int DuplicateCount { get; }
}
