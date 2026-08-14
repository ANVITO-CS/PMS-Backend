using Microsoft.AspNetCore.Mvc;
using ProjectManagement.Application.DTOs;
using ProjectManagement.Application.Interfaces;

namespace ProjectManagement.API.Controllers;

[Route("api/projects/{projectId:int}/tasks")]
public class ProjectTasksController : BaseApiController
{
    private readonly IProjectTaskService _taskService;

    public ProjectTasksController(IProjectTaskService taskService) => _taskService = taskService;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProjectTaskDto>>> GetForProject(int projectId, CancellationToken ct)
        => Ok(await _taskService.GetForProjectAsync(projectId, ct));

    [HttpPost]
    public async Task<ActionResult<ProjectTaskDto>> Create(int projectId, ProjectTaskCreateDto dto, CancellationToken ct)
        => Ok(await _taskService.CreateAsync(projectId, dto, CurrentUsername, ct));

    [HttpPut("{taskId:int}")]
    public async Task<ActionResult<ProjectTaskDto>> Update(int projectId, int taskId, ProjectTaskUpdateDto dto, CancellationToken ct)
        => Ok(await _taskService.UpdateAsync(projectId, taskId, dto, CurrentUsername, ct));

    [HttpDelete("{taskId:int}")]
    public async Task<IActionResult> Delete(int projectId, int taskId, CancellationToken ct)
    {
        await _taskService.DeleteAsync(projectId, taskId, CurrentUsername, ct);
        return NoContent();
    }
}
