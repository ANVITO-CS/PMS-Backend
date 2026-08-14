using ProjectManagement.Application.DTOs;

namespace ProjectManagement.Application.Interfaces;

public interface IProjectTaskService
{
    Task<IReadOnlyList<ProjectTaskDto>> GetForProjectAsync(int projectId, CancellationToken ct = default);
    Task<ProjectTaskDto> CreateAsync(int projectId, ProjectTaskCreateDto dto, string performedBy, CancellationToken ct = default);
    Task<ProjectTaskDto> UpdateAsync(int projectId, int taskId, ProjectTaskUpdateDto dto, string performedBy, CancellationToken ct = default);
    Task DeleteAsync(int projectId, int taskId, string performedBy, CancellationToken ct = default);
}
