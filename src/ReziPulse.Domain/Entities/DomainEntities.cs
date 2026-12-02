using ReziPulse.Domain.Common;
using ReziPulse.Domain.Events;
using ReziPulse.Domain.Exceptions;
using ReziPulse.Domain.ValueObjects;

namespace ReziPulse.Domain.Entities;

/// <summary>
/// [KÖVETELMÉNY: 7.f, 7.g (DDD + Aggregate Root) és 2.3.d (DateOnly / DateTimeOffset)]
/// Egy adott évi országos rezidensvizsga-időszakot reprezentáló Aggregate Root.
/// </summary>
public sealed class ExamSession : AggregateRoot
{
    private readonly List<CandidateResult> _results = [];

    public int Year { get; private set; }
    public string Title { get; private set; } = string.Empty;

    /// <summary>
    /// [KÖVETELMÉNY: 2.3.d (5 pont) - Dátumok helyes kezelése]
    /// A vizsga naptári napja DateOnly (mert nincs óra/perc jelentősége),
    /// az eredmények hivatalos publikálási ideje pedig időzóna-biztos DateTimeOffset.
    /// </summary>
    public DateOnly ExamDate { get; private set; }
    public DateTimeOffset PublishedAtUtc { get; private set; }
    public int MinimumPassingScore { get; private set; } = ExamScore.MinimumPassingThreshold;

    public IReadOnlyCollection<CandidateResult> Results => _results.AsReadOnly();

    private ExamSession() { } // EF Core

    public ExamSession(
        int year,
        string title,
        DateOnly examDate,
        DateTimeOffset publishedAtUtc,
        int minimumPassingScore = 570,
        int id = 0)
    {
        if (year < 2015 || year > 2035)
            throw new BusinessRuleValidationException("Az évszámnak 2015 és 2035 között kell lennie.");

        if (id > 0) Id = id;
        Year = year;
        Title = string.IsNullOrWhiteSpace(title) ? $"Rezidensvizsga {year}" : title.Trim();
        ExamDate = examDate;
        PublishedAtUtc = publishedAtUtc;
        MinimumPassingScore = minimumPassingScore;
    }

    /// <summary>
    /// Új vizsgaeredmények hozzáadása az aggregátumhoz és a Domain Event kiváltása.
    /// </summary>
    public void ImportResults(IEnumerable<CandidateResult> newResults, DateTimeOffset importedAtUtc)
    {
        var list = newResults.ToList();
        if (list.Count == 0)
            throw new BusinessRuleValidationException("Nem importálható üres eredménylista.");

        _results.AddRange(list);
        AddDomainEvent(new ExamResultsImportedEvent(Id, Year, list.Count, importedAtUtc));
    }
}

/// <summary>
/// [KÖVETELMÉNY: 5.1.d (Alternatív kulcs), 5.1.g (Owned Type), 5.1.h (Value Converter)]
/// Egy vizsgázó konkrét eredménye és választott szakterülete.
/// </summary>
public sealed class CandidateResult : ISoftDeletable
{
    public int Id { get; private set; }
    public int ExamSessionId { get; private set; }
    public int Year { get; private set; }

    /// <summary>
    /// [KÖVETELMÉNY: 5.1.d (5 pont) - Alternatív kulcs]
    /// Egy vizsgaidőszakon (ExamSessionId) belül a vizsgázó kódja (pl. "CJ-2024-001") egyedi.
    /// </summary>
    public string CandidateCode { get; private set; } = string.Empty;

    public UniversityCenterCode Center { get; private set; }
    public string SpecialtyName { get; private set; } = string.Empty;
    public ExamScore Score { get; private set; } = new(0);
    public int NationalRank { get; private set; }

    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAtUtc { get; set; }

    public ExamSession? ExamSession { get; private set; }

    private CandidateResult() { } // EF Core

    public CandidateResult(
        int examSessionId,
        int year,
        string candidateCode,
        UniversityCenterCode center,
        string specialtyName,
        ExamScore score,
        int nationalRank,
        int id = 0)
    {
        if (id > 0) Id = id;
        ExamSessionId = examSessionId;
        Year = year;
        CandidateCode = candidateCode.Trim().ToUpperInvariant();
        Center = center;
        SpecialtyName = specialtyName.Trim();
        Score = score;
        NationalRank = nationalRank;
    }
}

/// <summary>
/// [KÖVETELMÉNY: 5.3.a (8 pont - Optimista konkurencia) és 3.2.c (8 pont - Erőforrás-szintű jogosultság)]
/// A bejelentkezett jelölt saját felkészülési terve (Candidate Workspace).
/// </summary>
public sealed class StudyPlan : AggregateRoot
{
    public string OwnerUserId { get; private set; } = string.Empty;
    public string OwnerEmail { get; private set; } = string.Empty;
    public int TargetScore { get; private set; }
    public string PreferredSpecialty { get; private set; } = string.Empty;
    public UniversityCenterCode PreferredCenter { get; private set; }
    public int TargetExamYear { get; private set; }
    public string Notes { get; private set; } = string.Empty;
    public DateTimeOffset UpdatedAtUtc { get; private set; }

    /// <summary>
    /// [KÖVETELMÉNY: 5.3.a (8 pont) - Concurrency Token]
    /// Minden módosításkor új GUID-ot kap. Ha két kérés egyszerre próbálja felülírni ugyanazt a rekordot,
    /// az EF Core észleli, hogy a ConcurrencyStamp megváltozott, és DbUpdateConcurrencyException-t dob.
    /// </summary>
    public Guid ConcurrencyStamp { get; private set; } = Guid.NewGuid();

    private StudyPlan() { } // EF Core

    public StudyPlan(
        string ownerUserId,
        string ownerEmail,
        int targetScore,
        string preferredSpecialty,
        UniversityCenterCode preferredCenter,
        int targetExamYear,
        string notes,
        DateTimeOffset nowUtc,
        int id = 0)
    {
        ValidateTargetScore(targetScore);
        if (id > 0) Id = id;
        OwnerUserId = ownerUserId;
        OwnerEmail = ownerEmail;
        TargetScore = targetScore;
        PreferredSpecialty = preferredSpecialty.Trim();
        PreferredCenter = preferredCenter;
        TargetExamYear = targetExamYear;
        Notes = notes.Trim();
        UpdatedAtUtc = nowUtc;
        ConcurrencyStamp = Guid.NewGuid();
    }

    public void UpdatePlan(
        int targetScore,
        string preferredSpecialty,
        UniversityCenterCode preferredCenter,
        int targetExamYear,
        string notes,
        DateTimeOffset nowUtc)
    {
        ValidateTargetScore(targetScore);
        TargetScore = targetScore;
        PreferredSpecialty = preferredSpecialty.Trim();
        PreferredCenter = preferredCenter;
        TargetExamYear = targetExamYear;
        Notes = notes.Trim();
        UpdatedAtUtc = nowUtc;
        ConcurrencyStamp = Guid.NewGuid();
    }

    private static void ValidateTargetScore(int score)
    {
        if (score < ExamScore.MinimumPassingThreshold || score > ExamScore.MaxPossiblePoints)
        {
            throw new BusinessRuleValidationException(
                $"A célpontszámnak a minimum átmenő ({ExamScore.MinimumPassingThreshold}) és {ExamScore.MaxPossiblePoints} között kell lennie.");
        }
    }
}
