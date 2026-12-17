namespace Nazarix.Application.Exceptions;

/// <summary>
/// Raised when an optimistic concurrency check fails during persistence.
/// </summary>
public sealed class ConcurrencyConflictException(
    string message = "The record was modified concurrently by another process.",
    Exception? innerException = null)
    : Exception(message, innerException);
