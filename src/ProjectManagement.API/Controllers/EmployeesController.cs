using Microsoft.AspNetCore.Mvc;
using ProjectManagement.Application.Common;
using ProjectManagement.Application.DTOs;
using ProjectManagement.Application.Interfaces;

namespace ProjectManagement.API.Controllers;

public class EmployeesController : BaseApiController
{
    private readonly IEmployeeService _employeeService;

    public EmployeesController(IEmployeeService employeeService) => _employeeService = employeeService;

    /// <summary>Server-side paginated, searchable, sortable employee list.</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<EmployeeListItemDto>>> GetPaged(
        [FromQuery] PaginationParams pagination, [FromQuery] bool? activeOnly, CancellationToken ct)
        => Ok(await _employeeService.GetPagedAsync(pagination, activeOnly, ct));

    /// <summary>Lightweight typeahead search backing the Angular RxJS-debounced employee picker.</summary>
    [HttpGet("search")]
    public async Task<ActionResult<IReadOnlyList<EmployeeListItemDto>>> Search([FromQuery] string? term, [FromQuery] int max = 20, CancellationToken ct = default)
        => Ok(await _employeeService.SearchActiveAsync(term, max, ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<EmployeeListItemDto>> GetById(int id, CancellationToken ct)
        => Ok(await _employeeService.GetByIdAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<EmployeeListItemDto>> Create(EmployeeCreateDto dto, CancellationToken ct)
    {
        var created = await _employeeService.CreateAsync(dto, CurrentUsername, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<EmployeeListItemDto>> Update(int id, EmployeeUpdateDto dto, CancellationToken ct)
        => Ok(await _employeeService.UpdateAsync(id, dto, CurrentUsername, ct));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _employeeService.DeleteAsync(id, CurrentUsername, ct);
        return NoContent();
    }
}
