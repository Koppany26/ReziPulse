using MediatR;

namespace ReziPulse.Domain.Common;

/// <summary>
/// [KÖVETELMÉNY: 7.c (+5 pont) - Domain-események alkalmazása]
/// Minden domain esemény közös interfésze. A MediatR INotification-ből származik,
/// így amikor elmentjük az adatbázist, a MediatR automatikusan értesíti a feliratkozó handlereket.
/// </summary>
public interface IDomainEvent : INotification
{
    DateTimeOffset OccurredOn { get; }
}

/// <summary>
/// [KÖVETELMÉNY: 5.1.k (8 pont) - Soft Delete Global Query Filterrel]
/// Az ezt megvalósító entitások törléskor nem tűnnek el fizikailag az adatbázisból,
/// csak az IsDeleted mezőjük lesz true, és az EF Core automatikusan kiszűri őket a lekérdezésekből.
/// </summary>
public interface ISoftDeletable
{
    bool IsDeleted { get; set; }
    DateTimeOffset? DeletedAtUtc { get; set; }
}

/// <summary>
/// [KÖVETELMÉNY: 7.g (+5 pont) - Aggregate Root használata]
/// A DDD (Domain-Driven Design) aggregátum gyökér alaposztálya.
/// Feladata az entitás azonosítójának és a rajta keletkező Domain Eseményeknek a kezelése.
/// </summary>
public abstract class AggregateRoot : ISoftDeletable
{
    private readonly List<IDomainEvent> _domainEvents = [];

    public int Id { get; protected set; }
    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAtUtc { get; set; }

    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    protected void AddDomainEvent(IDomainEvent domainEvent) => _domainEvents.Add(domainEvent);

    public void ClearDomainEvents() => _domainEvents.Clear();
}
