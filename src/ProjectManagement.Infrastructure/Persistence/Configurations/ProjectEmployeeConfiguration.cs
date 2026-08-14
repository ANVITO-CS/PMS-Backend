using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectManagement.Domain.Entities;

namespace ProjectManagement.Infrastructure.Persistence.Configurations;

public class ProjectEmployeeConfiguration : IEntityTypeConfiguration<ProjectEmployee>
{
    public void Configure(EntityTypeBuilder<ProjectEmployee> builder)
    {
        builder.ToTable("ProjectEmployees");
        builder.HasKey(pe => pe.Id);

        // An employee cannot be assigned to the same project twice (enforced at DB level too).
        builder.HasIndex(pe => new { pe.ProjectId, pe.EmployeeId }).IsUnique();
        builder.HasIndex(pe => pe.EmployeeId);

        builder.HasOne(pe => pe.Project)
            .WithMany(p => p.AssignedEmployees)
            .HasForeignKey(pe => pe.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(pe => pe.Employee)
            .WithMany(e => e.ProjectAssignments)
            .HasForeignKey(pe => pe.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
