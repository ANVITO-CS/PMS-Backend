namespace ProjectManagement.Application.Exceptions;

// Thrown when a concurrent edit conflict is detected (EF Core DbUpdateConcurrencyException)
public class ConcurrencyConflictException : Exception
{
    public ConcurrencyConflictException(string message =
        "This record was modified by another user. Please reload and try again.") : base(message) { }
}
