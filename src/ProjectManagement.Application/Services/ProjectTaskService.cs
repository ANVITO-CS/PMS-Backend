using Microsoft.EntityFrameworkCore;
using ProjectManagement.Application.DTOs;
using ProjectManagement.Application.Exceptions;
using ProjectManagement.Application.Interfaces;
using ProjectManagement.Domain.Entities;
using ProjectManagement.Domain.Enums;

namespace ProjectManagement.Application.Services;

public class ProjectTaskService : IProjectTaskService
{
    private readonly IApplicationDbContext _db;
    private readonly IAuditService _audit;

    public ProjectTaskService(IApplicationDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    public async Task<IReadOnlyList<ProjectTaskDto>> GetForProjectAsync(int projectId, CancellationToken ct = default)
    {
        return await _db.ProjectTasks.AsNoTracking()
            .Where(t => t.ProjectId == projectId)
            .OrderBy(t => t.TaskName)
            .Select(t => new ProjectTaskDto(t.Id, t.ProjectId, t.TaskName, t.EmployeeId, t.Employee.FullName, t.EstimatedHours, t.ActualHours, t.Status))
            .ToListAsync(ct);
    }

    public async Task<ProjectTaskDto> CreateAsync(int projectId, ProjectTaskCreateDto dto, string performedBy, CancellationToken ct = default)
    {
        var project = await _db.Projects.FirstOrDefaultAsync(p => p.Id == projectId, ct)
            ?? throw new NotFoundException(nameof(Project), projectId);

        GuardNotCompleted(project);
        await ValidateAndThrow(dto.EmployeeId, projectId, dto.EstimatedHours, dto.ActualHours, dto.Status, ct);

        var task = new ProjectTask
        {
            ProjectId = projectId,
            TaskName = dto.TaskName,
            EmployeeId = dto.EmployeeId,
            EstimatedHours = dto.EstimatedHours,
            ActualHours = dto.ActualHours,
            Status = dto.Status,
            CreatedBy = performedBy
        };

        _db.ProjectTasks.Add(task);
        await _audit.LogAsync(nameof(ProjectTask), "new", "Created", $"Created task '{task.TaskName}' on project #{projectId}", ct);
        await _db.SaveChangesAsync(ct);

        var employee = await _db.Employees.AsNoTracking().FirstAsync(e => e.Id == task.EmployeeId, ct);
        return new ProjectTaskDto(task.Id, task.ProjectId, task.TaskName, task.EmployeeId, employee.FullName, task.EstimatedHours, task.ActualHours, task.Status);
    }

    public async Task<ProjectTaskDto> UpdateAsync(int projectId, int taskId, ProjectTaskUpdateDto dto, string performedBy, CancellationToken ct = default)
    {
        var project = await _db.Projects.FirstOrDefaultAsync(p => p.Id == projectId, ct)
            ?? throw new NotFoundException(nameof(Project), projectId);

        GuardNotCompleted(project);

        var task = await _db.ProjectTasks.FirstOrDefaultAsync(t => t.Id == taskId && t.ProjectId == projectId, ct)
            ?? throw new NotFoundException(nameof(ProjectTask), taskId);

        await ValidateAndThrow(dto.EmployeeId, projectId, dto.EstimatedHours, dto.ActualHours, dto.Status, ct);

        task.TaskName = dto.TaskName;
        task.EmployeeId = dto.EmployeeId;
        task.EstimatedHours = dto.EstimatedHours;
        task.ActualHours = dto.ActualHours;
        task.Status = dto.Status;
        task.UpdatedBy = performedBy;
        task.UpdatedAtUtc = DateTime.UtcNow;

        await _audit.LogAsync(nameof(ProjectTask), taskId.ToString(), "Updated", $"Updated task '{task.TaskName}' on project #{projectId}", ct);
        await _db.SaveChangesAsync(ct);

        var employee = await _db.Employees.AsNoTracking().FirstAsync(e => e.Id == task.EmployeeId, ct);
        return new ProjectTaskDto(task.Id, task.ProjectId, task.TaskName, task.EmployeeId, employee.FullName, task.EstimatedHours, task.ActualHours, task.Status);
    }

    public async Task DeleteAsync(int projectId, int taskId, string performedBy, CancellationToken ct = default)
    {
        var project = await _db.Projects.FirstOrDefaultAsync(p => p.Id == projectId, ct)
            ?? throw new NotFoundException(nameof(Project), projectId);

        GuardNotCompleted(project);

        var task = await _db.ProjectTasks.FirstOrDefaultAsync(t => t.Id == taskId && t.ProjectId == projectId, ct)
            ?? throw new NotFoundException(nameof(ProjectTask), taskId);

        _db.ProjectTasks.Remove(task);
        await _audit.LogAsync(nameof(ProjectTask), taskId.ToString(), "Deleted", $"Deleted task '{task.TaskName}' on project #{projectId}", ct);
        await _db.SaveChangesAsync(ct);
    }

    private async Task ValidateAndThrow(int employeeId, int projectId, decimal estimatedHours, decimal? actualHours, ProjectTaskStatus status, CancellationToken ct)
    {
        // Rule: the employee must belong to the project (i.e. be an assigned member of it).
        var belongsToProject = await _db.ProjectEmployees.AnyAsync(pa => pa.ProjectId == projectId && pa.EmployeeId == employeeId, ct);
        if (!belongsToProject)
            throw new BusinessRuleException("The selected employee is not assigned to this project.");

        // Rule: estimated hours must be > 0.
        if (estimatedHours <= 0)
            throw new BusinessRuleException("Estimated hours must be greater than 0.");

        // Rule: actual hours cannot be negative.
        if (actualHours.HasValue && actualHours < 0)
            throw new BusinessRuleException("Actual hours cannot be negative.");

        // Rule: if status is Completed, actual hours is mandatory.
        if (status == ProjectTaskStatus.Completed && !actualHours.HasValue)
            throw new BusinessRuleException("Actual hours is required when the task status is Completed.");
    }

    private static void GuardNotCompleted(Project project)
    {
        if (project.Status == ProjectStatus.Completed)
            throw new BusinessRuleException($"Project '{project.ProjectCode}' is Completed and its tasks cannot be modified.");
    }
}
