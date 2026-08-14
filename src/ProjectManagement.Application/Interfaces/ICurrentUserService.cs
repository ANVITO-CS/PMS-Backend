namespace ProjectManagement.Application.Interfaces;

public interface ICurrentUserService
{
    string? Username { get; }
    string? Role { get; }
    bool IsAuthenticated { get; }
}
