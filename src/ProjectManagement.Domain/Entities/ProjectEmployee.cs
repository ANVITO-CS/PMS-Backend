using ProjectManagement.Domain.Common;

namespace ProjectManagement.Domain.Entities;

// Join entity: an employee's assignment/allocation to a project
public class ProjectEmployee : BaseEntity
{
    public int ProjectId { get; set; }
    public Project Project { get; set; } = default!;

    public int EmployeeId { get; set; }
    public Employee Employee { get; set; } = default!;

    // Percentage of the employee's time allocated to this project (1-100)
    public int AllocationPercent { get; set; }

    public DateTime AssignedDateUtc { get; set; } = DateTime.UtcNow;
}
