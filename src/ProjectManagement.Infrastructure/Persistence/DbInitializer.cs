using Microsoft.EntityFrameworkCore;
using ProjectManagement.Domain.Entities;
using ProjectManagement.Domain.Enums;

namespace ProjectManagement.Infrastructure.Persistence;

// Applies pending migrations and seeds a minimal, deterministic dataset so the app is usable
// immediately after `dotnet ef database update`. Safe to run repeatedly (idempotent).
public static class DbInitializer
{
    public static async Task InitializeAsync(ApplicationDbContext db)
    {
        await db.Database.MigrateAsync();

        if (!await db.Users.AnyAsync())
        {
            db.Users.Add(new User
            {
                Username = "admin",
                // Default password: Admin@123 - CHANGE THIS after first login.
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
                Role = UserRole.Admin,
                IsActive = true
            });
        }

        if (!await db.Departments.AnyAsync())
        {
            var departments = new[]
            {
                new Department { Name = "Engineering" },
                new Department { Name = "Quality Assurance" },
                new Department { Name = "Human Resources" },
                new Department { Name = "Sales" },
                new Department { Name = "Operations" }
            };
            db.Departments.AddRange(departments);
            await db.SaveChangesAsync();

            var rng = new Random(42);
            var names = new[] { "Alex", "Jordan", "Taylor", "Morgan", "Casey", "Riley", "Sam", "Jamie", "Drew", "Cameron" };
            var surnames = new[] { "Smith", "Johnson", "Lee", "Brown", "Davis", "Wilson", "Clark", "Lewis", "Walker", "Hall" };

            var employees = new List<Employee>();
            for (var i = 1; i <= 40; i++)
            {
                var dept = departments[rng.Next(departments.Length)];
                employees.Add(new Employee
                {
                    FullName = $"{names[rng.Next(names.Length)]} {surnames[rng.Next(surnames.Length)]} {i}",
                    Email = $"employee{i}@example.com",
                    DepartmentId = dept.Id,
                    IsActive = rng.Next(10) > 1 // ~90% active
                });
            }
            db.Employees.AddRange(employees);
            await db.SaveChangesAsync();

            var projects = new List<Project>
            {
                new() { ProjectCode = "PRJ-1001", Name = "Customer Portal Revamp", StartDate = DateTime.UtcNow.AddMonths(-3), Status = ProjectStatus.InProgress },
                new() { ProjectCode = "PRJ-1002", Name = "Internal Reporting Suite", StartDate = DateTime.UtcNow.AddMonths(-6), EndDate = DateTime.UtcNow.AddMonths(-1), Status = ProjectStatus.Completed },
                new() { ProjectCode = "PRJ-1003", Name = "Mobile App - Phase 1", StartDate = DateTime.UtcNow.AddDays(-10), Status = ProjectStatus.NotStarted },
                new() { ProjectCode = "PRJ-1004", Name = "Payment Gateway Upgrade", StartDate = DateTime.UtcNow.AddMonths(-1), Status = ProjectStatus.OnHold }
            };
            db.Projects.AddRange(projects);
            await db.SaveChangesAsync();

            var activeEmployees = employees.Where(e => e.IsActive).ToList();
            foreach (var project in projects.Where(p => p.Status != ProjectStatus.NotStarted))
            {
                var assignees = activeEmployees.OrderBy(_ => rng.Next()).Take(3).ToList();
                foreach (var emp in assignees)
                {
                    db.ProjectEmployees.Add(new ProjectEmployee
                    {
                        ProjectId = project.Id,
                        EmployeeId = emp.Id,
                        AllocationPercent = 30,
                        AssignedDateUtc = DateTime.UtcNow
                    });
                }
                await db.SaveChangesAsync();

                foreach (var emp in assignees.Take(2))
                {
                    db.ProjectTasks.Add(new ProjectTask
                    {
                        ProjectId = project.Id,
                        TaskName = $"Initial setup - {emp.FullName.Split(' ')[0]}",
                        EmployeeId = emp.Id,
                        EstimatedHours = 8,
                        ActualHours = project.Status == ProjectStatus.Completed ? 8 : null,
                        Status = project.Status == ProjectStatus.Completed ? ProjectTaskStatus.Completed : ProjectTaskStatus.ToDo
                    });
                }
            }
        }

        await db.SaveChangesAsync();
    }
}
