namespace ProjectManagement.Application.Interfaces;

public interface IAuditService
{
    Task LogAsync(string entityName, string entityId, string action, string? details, CancellationToken ct = default);
}
