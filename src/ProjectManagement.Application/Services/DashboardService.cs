using Microsoft.EntityFrameworkCore;
using ProjectManagement.Application.DTOs;
using ProjectManagement.Application.Interfaces;
using ProjectManagement.Domain.Enums;

namespace ProjectManagement.Application.Services;

public class DashboardService : IDashboardService
{
    private readonly IApplicationDbContext _db;

    public DashboardService(IApplicationDbContext db) => _db = db;

    public async Task<DashboardDto> GetDashboardAsync(CancellationToken ct = default)
    {
        var totalEmployees = await _db.Employees.CountAsync(ct);
        var activeEmployees = await _db.Employees.CountAsync(e => e.IsActive, ct);
        var totalProjects = await _db.Projects.CountAsync(ct);
        var activeProjects = await _db.Projects.CountAsync(p => p.Status == ProjectStatus.InProgress, ct);

        var byDepartment = await _db.Departments
            .OrderByDescending(d => d.Employees.Count)
            .Select(d => new DepartmentEmployeeCountDto(d.Name, d.Employees.Count))
            .ToListAsync(ct);

        return new DashboardDto(totalEmployees, activeEmployees, totalProjects, activeProjects, byDepartment);
    }
}
