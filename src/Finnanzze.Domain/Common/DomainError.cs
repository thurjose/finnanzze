namespace Finnanzze.Domain.Common;

/// <summary>An expected failure, identified by a stable code that the front-end translates.</summary>
public sealed record DomainError(string Code);
