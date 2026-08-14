using ProjectManagement.Domain.Entities;

namespace ProjectManagement.Application.Interfaces;

public interface IJwtTokenService
{
    (string Token, DateTime ExpiresAtUtc) GenerateToken(User user);
}
