using ProjectManagement.Application.Common;
using ProjectManagement.Application.DTOs;

namespace ProjectManagement.Application.Interfaces;

public interface IEmployeeService
{
    Task<PagedResult<EmployeeListItemDto>> GetPagedAsync(PaginationParams pagination, bool? activeOnly, CancellationToken ct = default);
    Task<EmployeeListItemDto> GetByIdAsync(int id, CancellationToken ct = default);
    Task<EmployeeListItemDto> CreateAsync(EmployeeCreateDto dto, string performedBy, CancellationToken ct = default);
    Task<EmployeeListItemDto> UpdateAsync(int id, EmployeeUpdateDto dto, string performedBy, CancellationToken ct = default);
    Task DeleteAsync(int id, string performedBy, CancellationToken ct = default);

    // Lightweight search used by the Angular typeahead (RxJS debounced) - returns active employees only
    Task<IReadOnlyList<EmployeeListItemDto>> SearchActiveAsync(string? term, int maxResults, CancellationToken ct = default);
}
