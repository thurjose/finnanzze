namespace Finnanzze.Domain.Common;

public enum DomainErrorKind
{
    Validation = 1,
    NotFound = 2,
    Conflict = 3,
    Unauthorized = 4,
}

/// <summary>An expected failure, identified by a stable code that the front-end translates.</summary>
public sealed record DomainError(string Code, DomainErrorKind Kind = DomainErrorKind.Validation);
