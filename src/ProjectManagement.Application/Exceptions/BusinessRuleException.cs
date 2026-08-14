namespace ProjectManagement.Application.Exceptions;

// Thrown when an operation violates a domain/business rule (e.g. allocation > 100%,
// editing a Completed project, assigning an inactive employee, etc.)
public class BusinessRuleException : Exception
{
    public BusinessRuleException(string message) : base(message) { }
}
