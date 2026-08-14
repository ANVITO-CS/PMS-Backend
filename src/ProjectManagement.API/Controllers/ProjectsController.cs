using Microsoft.AspNetCore.Mvc;
using ProjectManagement.Application.Common;
using ProjectManagement.Application.DTOs;
using ProjectManagement.Application.Interfaces;

namespace ProjectManagement.API.Controllers;

public class ProjectsController : BaseApiController
{
    private readonly IProjectService _projectService;

    public ProjectsController(IProjectService projectService) => _projectService = projectService;

    /// <summary>Server-side paginated, searchable, sortable project list (req #11: never loads the full dataset).</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<ProjectListItemDto>>> GetPaged([FromQuery] PaginationParams pagination, CancellationToken ct)
        => Ok(await _projectService.GetPagedAsync(pagination, ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProjectDetailDto>> GetById(int id, CancellationToken ct)
        => Ok(await _projectService.GetByIdAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<ProjectDetailDto>> Create(ProjectCreateDto dto, CancellationToken ct)
    {
        var created = await _projectService.CreateAsync(dto, CurrentUsername, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Updates a project. Requires the RowVersion previously read by the client (optimistic concurrency, req #10).
    /// Returns 409 Conflict if another user updated the project in between.</summary>
    [HttpPut("{id:int}")]
    public async Task<ActionResult<ProjectDetailDto>> Update(int id, ProjectUpdateDto dto, CancellationToken ct)
        => Ok(await _projectService.UpdateAsync(id, dto, CurrentUsername, ct));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await _projectService.DeleteAsync(id, CurrentUsername, ct);
        return NoContent();
    }

    /// <summary>Assigns an active employee to the project with an allocation percentage (req #4 rules enforced server-side).</summary>
    [HttpPost("{id:int}/employees")]
    public async Task<ActionResult<ProjectDetailDto>> AssignEmployee(int id, AssignEmployeeDto dto, CancellationToken ct)
        => Ok(await _projectService.AssignEmployeeAsync(id, dto, CurrentUsername, ct));

    [HttpDelete("{id:int}/employees/{projectEmployeeId:int}")]
    public async Task<ActionResult<ProjectDetailDto>> RemoveEmployee(int id, int projectEmployeeId, CancellationToken ct)
        => Ok(await _projectService.RemoveEmployeeAsync(id, projectEmployeeId, CurrentUsername, ct));
}
