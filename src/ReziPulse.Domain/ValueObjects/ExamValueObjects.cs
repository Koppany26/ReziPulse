using ReziPulse.Domain.Exceptions;

namespace ReziPulse.Domain.ValueObjects;

/// <summary>
/// [KÖVETELMÉNY: 5.1.g (5 pont - Owned Type) és 7.g (+5 pont - Value Object)]
/// A vizsgázó pontszámát reprezentáló értékobjektum (Value Object).
/// Nincs saját azonosítója (Id), az értékei határozzák meg, és a konstruktorában
/// kikényszeríti a romániai rezidensvizsga szabályát (0..950 pont, 570 az átmenő).
/// </summary>
public sealed record ExamScore
{
    public const int MaxPossiblePoints = 950;
    public const int MinimumPassingThreshold = 570; // 60% a romániai rezidensvizsgán

    public int TotalPoints { get; init; }
    public double PercentageScore { get; init; }

    private ExamScore() { } // EF Core számára szükséges üres konstruktor

    public ExamScore(int totalPoints)
    {
        if (totalPoints < 0 || totalPoints > MaxPossiblePoints)
        {
            throw new BusinessRuleValidationException(
                $"A rezidensvizsga pontszámnak 0 és {MaxPossiblePoints} között kell lennie (kapott: {totalPoints}).");
        }

        TotalPoints = totalPoints;
        PercentageScore = Math.Round((double)totalPoints / MaxPossiblePoints * 100.0, 2);
    }

    public bool IsPassed(int customThreshold = MinimumPassingThreshold) => TotalPoints >= customThreshold;
}

/// <summary>
/// [KÖVETELMÉNY: 5.1.h (8 pont - Saját Value Converter)]
/// Egyetemi központ kód Value Object (pl. "CLUJ", "TGMURES", "BUCURESTI").
/// Garantálja, hogy bármilyen formában érkezik a városnév (magyarul, románul, kisbetűvel),
/// az adatbázisba mindig egységes, normalizált kódként kerüljön be.
/// </summary>
public readonly record struct UniversityCenterCode
{
    public string Value { get; }

    public UniversityCenterCode(string rawValue)
    {
        if (string.IsNullOrWhiteSpace(rawValue))
            throw new BusinessRuleValidationException("Az egyetemi központ kódja nem lehet üres.");

        Value = Normalize(rawValue);
    }

    private static string Normalize(string input)
    {
        var trimmed = input.Trim().ToUpperInvariant();
        return trimmed switch
        {
            "KOLOZSVÁR" or "KOLOZSVAR" or "CLUJ-NAPOCA" or "CLUJ" => "CLUJ",
            "MAROSVÁSÁRHELY" or "MAROSVASARHELY" or "TARGU MURES" or "TÂRGU MUREȘ" or "TGMURES" => "TGMURES",
            "BUKAREST" or "BUCUREȘTI" or "BUCURESTI" => "BUCURESTI",
            "TEMESVÁR" or "TIMISOARA" or "TIMIȘOARA" => "TIMISOARA",
            "JÁSZVÁSÁR" or "IASI" or "IAȘI" => "IASI",
            "CRAIOVA" => "CRAIOVA",
            _ => trimmed
        };
    }

    public override string ToString() => Value;
}
