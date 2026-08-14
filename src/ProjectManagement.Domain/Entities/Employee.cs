using ProjectManagement.Domain.Common;

namespace ProjectManagement.Domain.Entities;

public class Employee : BaseEntity
{
    public string FullName { get; set; } = default!;
    public string Email { get; set; } = default!;
    public bool IsActive { get; set; } = true;

    public int DepartmentId { get; set; }
    public Department Department { get; set; } = default!;

    public ICollection<ProjectEmployee> ProjectAssignments { get; set; } = new List<ProjectEmployee>();
    public ICollection<ProjectTask> Tasks { get; set; } = new List<ProjectTask>();
}
