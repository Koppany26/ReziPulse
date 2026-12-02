namespace ReziPulse.Domain.Exceptions;

/// <summary>
/// [KÖVETELMÉNY: 2.3.c (5 pont) - Egyedi kivételhierarchia kialakítása]
/// Minden üzleti/domain hiba közös ősosztálya.
/// A Web API-ban egy központi GlobalExceptionHandler fogja el ezeket, és alakítja át
/// szabványos ProblemDetails HTTP válasszá (404, 403, 409, 422), így nincs try-catch a Controllerekben!
/// </summary>
public abstract class ReziDomainException(string message, string errorCode) : Exception(message)
{
    public string ErrorCode { get; } = errorCode;
}

/// <summary>
/// Ha egy keresett entitás (pl. vizsgaév vagy tanulmányi terv) nem létezik -> HTTP 404 Not Found.
/// </summary>
public sealed class EntityNotFoundException(string entityName, object key)
    : ReziDomainException($"A keresett '{entityName}' ({key}) nem található.", "ENTITY_NOT_FOUND");

/// <summary>
/// Ha valaki más felhasználó tanulmányi tervét próbálja módosítani (3.2.c) -> HTTP 403 Forbidden.
/// </summary>
public sealed class ForbiddenResourceAccessException(string message)
    : ReziDomainException(message, "FORBIDDEN_RESOURCE_ACCESS");

/// <summary>
/// Ha ütközés történik (pl. optimista konkurencia vagy már létező vizsgaév) -> HTTP 409 Conflict.
/// </summary>
public sealed class DomainConflictException(string message)
    : ReziDomainException(message, "DOMAIN_CONFLICT");

/// <summary>
/// Ha egy üzleti szabály sérül (pl. érvénytelen pontszám: < 0 vagy > 950) -> HTTP 422 Unprocessable Entity.
/// </summary>
public sealed class BusinessRuleValidationException(string message)
    : ReziDomainException(message, "BUSINESS_RULE_VIOLATION");
