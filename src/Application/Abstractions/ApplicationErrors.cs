namespace WorkPac.Applications.Application.Abstractions;

/// <summary>Requested application doesn't exist (→ 404).</summary>
public sealed class NotFoundException(string message) : Exception(message);

/// <summary>A (candidate, job) application already exists (→ 409).</summary>
public sealed class DuplicateApplicationException(string candidateRef, string jobRef)
    : Exception($"An application already exists for candidate '{candidateRef}' and job '{jobRef}'.");

/// <summary>The client's If-Match version is stale, or a concurrent writer won (→ 412).</summary>
public sealed class ConcurrencyException(string message) : Exception(message);

/// <summary>The caller's role/ownership doesn't permit this action (→ 403).</summary>
public sealed class ForbiddenException(string message) : Exception(message);

/// <summary>A referenced candidate or job isn't known to the read model (→ 422).</summary>
public sealed class UnknownReferenceException(string message) : Exception(message);
