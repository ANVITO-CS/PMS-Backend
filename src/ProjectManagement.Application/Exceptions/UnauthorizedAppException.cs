namespace ProjectManagement.Application.Exceptions;

public class UnauthorizedAppException : Exception
{
    public UnauthorizedAppException(string message = "Invalid credentials.") : base(message) { }
}
