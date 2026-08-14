using ProjectManagement.Domain.Common;
using ProjectManagement.Domain.Enums;

namespace ProjectManagement.Domain.Entities;

public class Project : BaseEntity
{
    public string ProjectCode { get; set; } = default!;
    public string Name { get; set; } = default!;
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public ProjectStatus Status { get; set; } = ProjectStatus.NotStarted;

    // Concurrency token - EF Core maps byte[] with [Timestamp] to rowversion in SQL Server
    [System.ComponentModel.DataAnnotations.Timestamp]
    public byte[] RowVersion { get; set; } = default!;

    public ICollection<ProjectEmployee> AssignedEmployees { get; set; } = new List<ProjectEmployee>();
    public ICollection<ProjectTask> Tasks { get; set; } = new List<ProjectTask>();
}
