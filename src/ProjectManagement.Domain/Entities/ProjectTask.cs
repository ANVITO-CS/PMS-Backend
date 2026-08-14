using ProjectManagement.Domain.Common;
using ProjectManagement.Domain.Enums;

namespace ProjectManagement.Domain.Entities;

public class ProjectTask : BaseEntity
{
    public int ProjectId { get; set; }
    public Project Project { get; set; } = default!;

    public string TaskName { get; set; } = default!;

    public int EmployeeId { get; set; }
    public Employee Employee { get; set; } = default!;

    public decimal EstimatedHours { get; set; }
    public decimal? ActualHours { get; set; }

    public ProjectTaskStatus Status { get; set; } = ProjectTaskStatus.ToDo;
}
