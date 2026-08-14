using ProjectManagement.Domain.Common;

namespace ProjectManagement.Domain.Entities;

public class AuditLog : BaseEntity
{
    public string EntityName { get; set; } = default!;
    public string EntityId { get; set; } = default!;
    public string Action { get; set; } = default!;
    public string? Details { get; set; }
    public string PerformedBy { get; set; } = default!;
    public DateTime PerformedAtUtc { get; set; } = DateTime.UtcNow;
}
