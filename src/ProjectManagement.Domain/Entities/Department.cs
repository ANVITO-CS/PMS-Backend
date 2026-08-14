using ProjectManagement.Domain.Common;

namespace ProjectManagement.Domain.Entities;

public class Department : BaseEntity
{
    public string Name { get; set; } = default!;

    public ICollection<Employee> Employees { get; set; } = new List<Employee>();
}
