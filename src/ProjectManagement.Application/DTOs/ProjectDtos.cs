using ProjectManagement.Domain.Enums;

namespace ProjectManagement.Application.DTOs;

public record ProjectListItemDto(
    int Id,
    string ProjectCode,
    string Name,
    DateTime StartDate,
    DateTime? EndDate,
    ProjectStatus Status,
    int AssignedEmployeeCount,
    int TaskCount);

public record ProjectDetailDto(
    int Id,
    string ProjectCode,
    string Name,
    DateTime StartDate,
    DateTime? EndDate,
    ProjectStatus Status,
    string RowVersion, // base64-encoded concurrency token, round-tripped by the client
    IReadOnlyList<ProjectEmployeeDto> AssignedEmployees,
    IReadOnlyList<ProjectTaskDto> Tasks);

public record ProjectCreateDto(
    string ProjectCode,
    string Name,
    DateTime StartDate,
    DateTime? EndDate,
    ProjectStatus Status);

public record ProjectUpdateDto(
    string ProjectCode,
    string Name,
    DateTime StartDate,
    DateTime? EndDate,
    ProjectStatus Status,
    string RowVersion);
