using ProjectManagement.Application.Common;
using ProjectManagement.Application.DTOs;

namespace ProjectManagement.Application.Interfaces;

public interface IProjectService
{
    Task<PagedResult<ProjectListItemDto>> GetPagedAsync(PaginationParams pagination, CancellationToken ct = default);
    Task<ProjectDetailDto> GetByIdAsync(int id, CancellationToken ct = default);
    Task<ProjectDetailDto> CreateAsync(ProjectCreateDto dto, string performedBy, CancellationToken ct = default);
    Task<ProjectDetailDto> UpdateAsync(int id, ProjectUpdateDto dto, string performedBy, CancellationToken ct = default);
    Task DeleteAsync(int id, string performedBy, CancellationToken ct = default);

    Task<ProjectDetailDto> AssignEmployeeAsync(int projectId, AssignEmployeeDto dto, string performedBy, CancellationToken ct = default);
    Task<ProjectDetailDto> RemoveEmployeeAsync(int projectId, int projectEmployeeId, string performedBy, CancellationToken ct = default);
}
