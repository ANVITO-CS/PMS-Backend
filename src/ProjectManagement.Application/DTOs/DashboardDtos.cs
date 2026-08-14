namespace ProjectManagement.Application.DTOs;

public record DepartmentEmployeeCountDto(string DepartmentName, int EmployeeCount);

public record DashboardDto(
    int TotalEmployees,
    int ActiveEmployees,
    int TotalProjects,
    int ActiveProjects,
    IReadOnlyList<DepartmentEmployeeCountDto> DepartmentWiseEmployeeCount);
