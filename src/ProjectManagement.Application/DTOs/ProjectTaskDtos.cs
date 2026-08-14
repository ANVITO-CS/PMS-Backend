using ProjectManagement.Domain.Enums;

namespace ProjectManagement.Application.DTOs;

public record ProjectTaskDto(
    int Id,
    int ProjectId,
    string TaskName,
    int EmployeeId,
    string EmployeeName,
    decimal EstimatedHours,
    decimal? ActualHours,
    ProjectTaskStatus Status);

public record ProjectTaskCreateDto(
    string TaskName,
    int EmployeeId,
    decimal EstimatedHours,
    decimal? ActualHours,
    ProjectTaskStatus Status);

public record ProjectTaskUpdateDto(
    string TaskName,
    int EmployeeId,
    decimal EstimatedHours,
    decimal? ActualHours,
    ProjectTaskStatus Status);
