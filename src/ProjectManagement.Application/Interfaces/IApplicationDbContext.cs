using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using ProjectManagement.Domain.Entities;

namespace ProjectManagement.Application.Interfaces;

// Abstraction over the EF Core DbContext so Application never references Infrastructure/EF directly.
public interface IApplicationDbContext
{
    DbSet<User> Users { get; }
    DbSet<Department> Departments { get; }
    DbSet<Employee> Employees { get; }
    DbSet<Project> Projects { get; }
    DbSet<ProjectEmployee> ProjectEmployees { get; }
    DbSet<ProjectTask> ProjectTasks { get; }
    DbSet<AuditLog> AuditLogs { get; }

    // Exposes change-tracking access (needed e.g. to set the original RowVersion
    // value for optimistic-concurrency checks before an update).
    EntityEntry<TEntity> Entry<TEntity>(TEntity entity) where TEntity : class;

    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
