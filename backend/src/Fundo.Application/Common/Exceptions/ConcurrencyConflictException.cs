namespace Fundo.Application.Common.Exceptions;

/// <summary>
/// Thrown when a save operation detects a concurrent modification (e.g. two payments racing
/// on the same loan). Keeps EF Core's DbUpdateConcurrencyException an Infrastructure detail.
/// </summary>
public sealed class ConcurrencyConflictException : Exception
{
    public ConcurrencyConflictException(string message) : base(message)
    {
    }
}
