using ProjectManagement.Application.Interfaces;
using ProjectManagement.Domain.Entities;

namespace ProjectManagement.Application.Services;

public class AuditService : IAuditService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public AuditService(IApplicationDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task LogAsync(string entityName, string entityId, string action, string? details, CancellationToken ct = default)
    {
        _db.AuditLogs.Add(new AuditLog
        {
            EntityName = entityName,
            EntityId = entityId,
            Action = action,
            Details = details,
            PerformedBy = _currentUser.Username ?? "system",
            PerformedAtUtc = DateTime.UtcNow
        });
        // Intentionally not calling SaveChangesAsync here - callers persist audit rows
        // as part of the same unit of work as the business change (see individual services).
        await Task.CompletedTask;
    }
}
