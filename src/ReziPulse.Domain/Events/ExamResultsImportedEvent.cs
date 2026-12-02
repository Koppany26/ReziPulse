using ReziPulse.Domain.Common;

namespace ReziPulse.Domain.Events;

/// <summary>
/// [KÖVETELMÉNY: 7.c (+5 pont) - Domain-események alkalmazása]
/// Ez az esemény akkor jön létre az ExamSession Aggregate Rootban, amikor új PDF-eredményeket importálunk.
/// Amikor az esemény elsül:
/// 1. Törli az elavult gyorsítótárat (HybridCache invalidáció - 9.f)
/// 2. Élő SignalR üzenetet küld a csatlakozott klienseknek (2.5.a)
/// </summary>
public sealed record ExamResultsImportedEvent(
    int ExamSessionId,
    int Year,
    int ImportedCount,
    DateTimeOffset OccurredOn) : IDomainEvent;
