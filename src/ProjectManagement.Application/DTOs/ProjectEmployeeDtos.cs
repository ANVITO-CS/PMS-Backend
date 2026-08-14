namespace ProjectManagement.Application.DTOs;

public record ProjectEmployeeDto(
    int Id,
    int EmployeeId,
    string EmployeeName,
    int AllocationPercent,
    DateTime AssignedDateUtc);

public record AssignEmployeeDto(int EmployeeId, int AllocationPercent);
