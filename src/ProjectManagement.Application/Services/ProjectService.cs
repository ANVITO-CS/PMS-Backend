using Microsoft.EntityFrameworkCore;
using ProjectManagement.Application.Common;
using ProjectManagement.Application.DTOs;
using ProjectManagement.Application.Exceptions;
using ProjectManagement.Application.Interfaces;
using ProjectManagement.Domain.Entities;
using ProjectManagement.Domain.Enums;

namespace ProjectManagement.Application.Services;

public class ProjectService : IProjectService
{
    // Total allowed allocation across all of an employee's active projects.
    private const int MaxAllocationPercent = 100;

    private readonly IApplicationDbContext _db;
    private readonly IAuditService _audit;

    public ProjectService(IApplicationDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    public async Task<PagedResult<ProjectListItemDto>> GetPagedAsync(PaginationParams pagination, CancellationToken ct = default)
    {
        IQueryable<Project> query = _db.Projects.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(pagination.Search))
        {
            var term = pagination.Search.Trim();
            query = query.Where(p => EF.Functions.Like(p.Name, $"%{term}%") || EF.Functions.Like(p.ProjectCode, $"%{term}%"));
        }

        query = pagination.SortBy?.ToLowerInvariant() switch
        {
            "code" => pagination.SortDescending ? query.OrderByDescending(p => p.ProjectCode) : query.OrderBy(p => p.ProjectCode),
            "startdate" => pagination.SortDescending ? query.OrderByDescending(p => p.StartDate) : query.OrderBy(p => p.StartDate),
            "status" => pagination.SortDescending ? query.OrderByDescending(p => p.Status) : query.OrderBy(p => p.Status),
            _ => pagination.SortDescending ? query.OrderByDescending(p => p.Name) : query.OrderBy(p => p.Name)
        };

        var totalCount = await query.CountAsync(ct);

        var items = await query
            .Skip((pagination.PageNumber - 1) * pagination.PageSize)
            .Take(pagination.PageSize)
            .Select(p => new ProjectListItemDto(
                p.Id, p.ProjectCode, p.Name, p.StartDate, p.EndDate, p.Status,
                p.AssignedEmployees.Count, p.Tasks.Count))
            .ToListAsync(ct);

        return PagedResult<ProjectListItemDto>.Create(items, totalCount, pagination.PageNumber, pagination.PageSize);
    }

    public async Task<ProjectDetailDto> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var project = await _db.Projects.AsNoTracking()
            .Include(p => p.AssignedEmployees).ThenInclude(pa => pa.Employee)
            .Include(p => p.Tasks).ThenInclude(t => t.Employee)
            .FirstOrDefaultAsync(p => p.Id == id, ct)
            ?? throw new NotFoundException(nameof(Project), id);

        return ToDetailDto(project);
    }

    public async Task<ProjectDetailDto> CreateAsync(ProjectCreateDto dto, string performedBy, CancellationToken ct = default)
    {
        var codeTaken = await _db.Projects.AnyAsync(p => p.ProjectCode == dto.ProjectCode, ct);
        if (codeTaken)
            throw new BusinessRuleException($"Project code '{dto.ProjectCode}' is already in use.");

        if (dto.EndDate.HasValue && dto.EndDate < dto.StartDate)
            throw new BusinessRuleException("End date cannot be before the start date.");

        var project = new Project
        {
            ProjectCode = dto.ProjectCode,
            Name = dto.Name,
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            Status = dto.Status,
            CreatedBy = performedBy
        };

        _db.Projects.Add(project);
        await _audit.LogAsync(nameof(Project), "new", "Created", $"Created project '{project.ProjectCode}'", ct);
        await _db.SaveChangesAsync(ct);

        return await GetByIdAsync(project.Id, ct);
    }

    public async Task<ProjectDetailDto> UpdateAsync(int id, ProjectUpdateDto dto, string performedBy, CancellationToken ct = default)
    {
        var project = await _db.Projects.FirstOrDefaultAsync(p => p.Id == id, ct)
            ?? throw new NotFoundException(nameof(Project), id);

        GuardNotCompleted(project, "modify");

        var codeTaken = await _db.Projects.AnyAsync(p => p.ProjectCode == dto.ProjectCode && p.Id != id, ct);
        if (codeTaken)
            throw new BusinessRuleException($"Project code '{dto.ProjectCode}' is already in use.");

        if (dto.EndDate.HasValue && dto.EndDate < dto.StartDate)
            throw new BusinessRuleException("End date cannot be before the start date.");

        // Optimistic concurrency: the client must send back the RowVersion it last read.
        // If another user updated the row in between, EF Core throws DbUpdateConcurrencyException.
        _db.Entry(project).Property(p => p.RowVersion).OriginalValue = Convert.FromBase64String(dto.RowVersion);

        project.ProjectCode = dto.ProjectCode;
        project.Name = dto.Name;
        project.StartDate = dto.StartDate;
        project.EndDate = dto.EndDate;
        project.Status = dto.Status;
        project.UpdatedBy = performedBy;
        project.UpdatedAtUtc = DateTime.UtcNow;

        await _audit.LogAsync(nameof(Project), id.ToString(), "Updated", $"Updated project '{project.ProjectCode}'", ct);

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConcurrencyConflictException();
        }

        return await GetByIdAsync(id, ct);
    }

    public async Task DeleteAsync(int id, string performedBy, CancellationToken ct = default)
    {
        var project = await _db.Projects.FirstOrDefaultAsync(p => p.Id == id, ct)
            ?? throw new NotFoundException(nameof(Project), id);

        _db.Projects.Remove(project); // cascade removes ProjectEmployees / ProjectTasks - see EF configuration
        await _audit.LogAsync(nameof(Project), id.ToString(), "Deleted", $"Deleted project '{project.ProjectCode}'", ct);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<ProjectDetailDto> AssignEmployeeAsync(int projectId, AssignEmployeeDto dto, string performedBy, CancellationToken ct = default)
    {
        var project = await _db.Projects.FirstOrDefaultAsync(p => p.Id == projectId, ct)
            ?? throw new NotFoundException(nameof(Project), projectId);

        GuardNotCompleted(project, "modify employee assignments for");

        if (dto.AllocationPercent <= 0 || dto.AllocationPercent > MaxAllocationPercent)
            throw new BusinessRuleException($"Allocation must be between 1 and {MaxAllocationPercent}.");

        var employee = await _db.Employees.FirstOrDefaultAsync(e => e.Id == dto.EmployeeId, ct)
            ?? throw new NotFoundException(nameof(Employee), dto.EmployeeId);

        // Rule: only active employees can be assigned.
        if (!employee.IsActive)
            throw new BusinessRuleException($"Employee '{employee.FullName}' is inactive and cannot be assigned to a project.");

        // Rule: an employee cannot be assigned to the same project twice.
        var alreadyAssigned = await _db.ProjectEmployees
            .AnyAsync(pa => pa.ProjectId == projectId && pa.EmployeeId == dto.EmployeeId, ct);
        if (alreadyAssigned)
            throw new BusinessRuleException($"'{employee.FullName}' is already assigned to this project.");

        // Rule: total allocation across all of the employee's projects cannot exceed 100%.
        var currentAllocation = await _db.ProjectEmployees
            .Where(pa => pa.EmployeeId == dto.EmployeeId)
            .SumAsync(pa => (int?)pa.AllocationPercent, ct) ?? 0;

        if (currentAllocation + dto.AllocationPercent > MaxAllocationPercent)
            throw new BusinessRuleException(
                $"'{employee.FullName}' is already allocated {currentAllocation}%. Adding {dto.AllocationPercent}% would exceed {MaxAllocationPercent}%.");

        var assignment = new ProjectEmployee
        {
            ProjectId = projectId,
            EmployeeId = dto.EmployeeId,
            AllocationPercent = dto.AllocationPercent,
            AssignedDateUtc = DateTime.UtcNow,
            CreatedBy = performedBy
        };

        _db.ProjectEmployees.Add(assignment);
        await _audit.LogAsync(nameof(ProjectEmployee), projectId.ToString(), "AssignedEmployee",
            $"Assigned '{employee.FullName}' at {dto.AllocationPercent}% to project #{projectId}", ct);
        await _db.SaveChangesAsync(ct);

        return await GetByIdAsync(projectId, ct);
    }

    public async Task<ProjectDetailDto> RemoveEmployeeAsync(int projectId, int projectEmployeeId, string performedBy, CancellationToken ct = default)
    {
        var project = await _db.Projects.FirstOrDefaultAsync(p => p.Id == projectId, ct)
            ?? throw new NotFoundException(nameof(Project), projectId);

        GuardNotCompleted(project, "modify employee assignments for");

        var assignment = await _db.ProjectEmployees.Include(pa => pa.Employee)
            .FirstOrDefaultAsync(pa => pa.Id == projectEmployeeId && pa.ProjectId == projectId, ct)
            ?? throw new NotFoundException(nameof(ProjectEmployee), projectEmployeeId);

        var hasOpenTasks = await _db.ProjectTasks
            .AnyAsync(t => t.ProjectId == projectId && t.EmployeeId == assignment.EmployeeId && t.Status != ProjectTaskStatus.Completed, ct);
        if (hasOpenTasks)
            throw new BusinessRuleException($"'{assignment.Employee.FullName}' has open tasks on this project and cannot be removed.");

        _db.ProjectEmployees.Remove(assignment);
        await _audit.LogAsync(nameof(ProjectEmployee), projectId.ToString(), "RemovedEmployee",
            $"Removed '{assignment.Employee.FullName}' from project #{projectId}", ct);
        await _db.SaveChangesAsync(ct);

        return await GetByIdAsync(projectId, ct);
    }

    private static void GuardNotCompleted(Project project, string action)
    {
        // Business rule: a Completed project can be viewed but never modified.
        if (project.Status == ProjectStatus.Completed)
            throw new BusinessRuleException($"Project '{project.ProjectCode}' is Completed and cannot {action}.");
    }

    private static ProjectDetailDto ToDetailDto(Project project) => new(
        project.Id,
        project.ProjectCode,
        project.Name,
        project.StartDate,
        project.EndDate,
        project.Status,
        Convert.ToBase64String(project.RowVersion),
        project.AssignedEmployees
            .Select(pa => new ProjectEmployeeDto(pa.Id, pa.EmployeeId, pa.Employee.FullName, pa.AllocationPercent, pa.AssignedDateUtc))
            .OrderBy(x => x.EmployeeName)
            .ToList(),
        project.Tasks
            .Select(t => new ProjectTaskDto(t.Id, t.ProjectId, t.TaskName, t.EmployeeId, t.Employee.FullName, t.EstimatedHours, t.ActualHours, t.Status))
            .OrderBy(x => x.TaskName)
            .ToList());
}
