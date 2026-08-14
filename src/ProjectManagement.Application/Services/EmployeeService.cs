using Microsoft.EntityFrameworkCore;
using ProjectManagement.Application.Common;
using ProjectManagement.Application.DTOs;
using ProjectManagement.Application.Exceptions;
using ProjectManagement.Application.Interfaces;
using ProjectManagement.Domain.Entities;

namespace ProjectManagement.Application.Services;

public class EmployeeService : IEmployeeService
{
    private readonly IApplicationDbContext _db;
    private readonly IAuditService _audit;

    public EmployeeService(IApplicationDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    private static IQueryable<EmployeeListItemDto> ProjectToDto(IQueryable<Employee> query) =>
        query.Select(e => new EmployeeListItemDto(
            e.Id,
            e.FullName,
            e.Email,
            e.IsActive,
            e.DepartmentId,
            e.Department.Name,
            e.ProjectAssignments.Sum(pa => (int?)pa.AllocationPercent) ?? 0));

    public async Task<PagedResult<EmployeeListItemDto>> GetPagedAsync(PaginationParams pagination, bool? activeOnly, CancellationToken ct = default)
    {
        IQueryable<Employee> query = _db.Employees.AsNoTracking();

        if (activeOnly.HasValue)
            query = query.Where(e => e.IsActive == activeOnly.Value);

        if (!string.IsNullOrWhiteSpace(pagination.Search))
        {
            var term = pagination.Search.Trim();
            query = query.Where(e => EF.Functions.Like(e.FullName, $"%{term}%") || EF.Functions.Like(e.Email, $"%{term}%"));
        }

        query = pagination.SortBy?.ToLowerInvariant() switch
        {
            "email" => pagination.SortDescending ? query.OrderByDescending(e => e.Email) : query.OrderBy(e => e.Email),
            "department" => pagination.SortDescending ? query.OrderByDescending(e => e.Department.Name) : query.OrderBy(e => e.Department.Name),
            _ => pagination.SortDescending ? query.OrderByDescending(e => e.FullName) : query.OrderBy(e => e.FullName)
        };

        var totalCount = await query.CountAsync(ct);

        var items = await ProjectToDto(query)
            .Skip((pagination.PageNumber - 1) * pagination.PageSize)
            .Take(pagination.PageSize)
            .ToListAsync(ct);

        return PagedResult<EmployeeListItemDto>.Create(items, totalCount, pagination.PageNumber, pagination.PageSize);
    }

    public async Task<EmployeeListItemDto> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var dto = await ProjectToDto(_db.Employees.AsNoTracking().Where(e => e.Id == id)).FirstOrDefaultAsync(ct);
        return dto ?? throw new NotFoundException(nameof(Employee), id);
    }

    public async Task<EmployeeListItemDto> CreateAsync(EmployeeCreateDto dto, string performedBy, CancellationToken ct = default)
    {
        var departmentExists = await _db.Departments.AnyAsync(d => d.Id == dto.DepartmentId, ct);
        if (!departmentExists)
            throw new BusinessRuleException("The selected department does not exist.");

        var emailTaken = await _db.Employees.AnyAsync(e => e.Email == dto.Email, ct);
        if (emailTaken)
            throw new BusinessRuleException($"An employee with email '{dto.Email}' already exists.");

        var employee = new Employee
        {
            FullName = dto.FullName,
            Email = dto.Email,
            DepartmentId = dto.DepartmentId,
            IsActive = dto.IsActive,
            CreatedBy = performedBy
        };

        _db.Employees.Add(employee);
        await _audit.LogAsync(nameof(Employee), "new", "Created", $"Created employee '{employee.FullName}'", ct);
        await _db.SaveChangesAsync(ct);

        return await GetByIdAsync(employee.Id, ct);
    }

    public async Task<EmployeeListItemDto> UpdateAsync(int id, EmployeeUpdateDto dto, string performedBy, CancellationToken ct = default)
    {
        var employee = await _db.Employees.FirstOrDefaultAsync(e => e.Id == id, ct)
            ?? throw new NotFoundException(nameof(Employee), id);

        var departmentExists = await _db.Departments.AnyAsync(d => d.Id == dto.DepartmentId, ct);
        if (!departmentExists)
            throw new BusinessRuleException("The selected department does not exist.");

        var emailTaken = await _db.Employees.AnyAsync(e => e.Email == dto.Email && e.Id != id, ct);
        if (emailTaken)
            throw new BusinessRuleException($"An employee with email '{dto.Email}' already exists.");

        // Deactivating an employee who is currently assigned to non-completed projects is still allowed,
        // but they can no longer be newly assigned (enforced in ProjectService.AssignEmployeeAsync).
        employee.FullName = dto.FullName;
        employee.Email = dto.Email;
        employee.DepartmentId = dto.DepartmentId;
        employee.IsActive = dto.IsActive;
        employee.UpdatedBy = performedBy;
        employee.UpdatedAtUtc = DateTime.UtcNow;

        await _audit.LogAsync(nameof(Employee), id.ToString(), "Updated", $"Updated employee '{employee.FullName}'", ct);
        await _db.SaveChangesAsync(ct);

        return await GetByIdAsync(id, ct);
    }

    public async Task DeleteAsync(int id, string performedBy, CancellationToken ct = default)
    {
        var employee = await _db.Employees.FirstOrDefaultAsync(e => e.Id == id, ct)
            ?? throw new NotFoundException(nameof(Employee), id);

        var hasAssignments = await _db.ProjectEmployees.AnyAsync(pa => pa.EmployeeId == id, ct);
        if (hasAssignments)
            throw new BusinessRuleException("Cannot delete an employee who has project assignments. Deactivate them instead.");

        _db.Employees.Remove(employee);
        await _audit.LogAsync(nameof(Employee), id.ToString(), "Deleted", $"Deleted employee '{employee.FullName}'", ct);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<EmployeeListItemDto>> SearchActiveAsync(string? term, int maxResults, CancellationToken ct = default)
    {
        IQueryable<Employee> query = _db.Employees.AsNoTracking().Where(e => e.IsActive);

        if (!string.IsNullOrWhiteSpace(term))
        {
            var t = term.Trim();
            query = query.Where(e => EF.Functions.Like(e.FullName, $"%{t}%") || EF.Functions.Like(e.Email, $"%{t}%"));
        }

        return await ProjectToDto(query.OrderBy(e => e.FullName)).Take(maxResults).ToListAsync(ct);
    }
}
