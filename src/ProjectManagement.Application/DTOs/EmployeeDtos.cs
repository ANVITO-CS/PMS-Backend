namespace ProjectManagement.Application.DTOs;

public record EmployeeListItemDto(
    int Id,
    string FullName,
    string Email,
    bool IsActive,
    int DepartmentId,
    string DepartmentName,
    int TotalAllocationPercent);

public record EmployeeCreateDto(string FullName, string Email, int DepartmentId, bool IsActive);

public record EmployeeUpdateDto(string FullName, string Email, int DepartmentId, bool IsActive);
