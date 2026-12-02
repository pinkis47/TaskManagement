using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagement.Application.DTOs;
using TaskManagement.Application.Interfaces;

namespace TaskManagement.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/tasks")]
public sealed class TasksController(ITaskService tasks) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<TaskPageResponse<TaskResponse>>>> GetAll([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize is < 1 or > 100 || (long)(page - 1) * pageSize > int.MaxValue)
            return BadRequest(ApiResponse<object>.Fail("Page must be at least 1 and pageSize must be between 1 and 100."));
        var result = await tasks.GetAllAsync(CurrentUserId(), page, pageSize, cancellationToken);
        return Ok(ApiResponse<TaskPageResponse<TaskResponse>>.Ok(result));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ApiResponse<TaskResponse>>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await tasks.GetByIdAsync(id, CurrentUserId(), cancellationToken);
        return Ok(ApiResponse<TaskResponse>.Ok(result));
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<TaskResponse>>> Create(CreateTaskRequest request, CancellationToken cancellationToken)
    {
        var result = await tasks.CreateAsync(request, CurrentUserId(), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, ApiResponse<TaskResponse>.Ok(result, "Task created successfully."));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ApiResponse<TaskResponse>>> Update(Guid id, UpdateTaskRequest request, CancellationToken cancellationToken)
    {
        var result = await tasks.UpdateAsync(id, request, CurrentUserId(), cancellationToken);
        return Ok(ApiResponse<TaskResponse>.Ok(result, "Task updated successfully."));
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult<ApiResponse<object>>> Delete(Guid id, CancellationToken cancellationToken)
    {
        await tasks.DeleteAsync(id, CurrentUserId(), cancellationToken);
        return Ok(ApiResponse<object>.Ok(null, "Task deleted successfully."));
    }

    private Guid CurrentUserId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(claim, out var userId) ? userId : throw new UnauthorizedAccessException("Invalid authenticated user.");
    }
}
