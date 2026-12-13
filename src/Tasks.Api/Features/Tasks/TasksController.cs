using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Tasks.Application.Interfaces;
using Tasks.Application.Types;
using Tasks.Domain.Common.Results;

namespace Tasks.Api.Features.Tasks;

file static class Extensions
{
    internal static ObjectResult ToProblemResult(this Error e) => e switch
    {
        NotFound n => new ObjectResult(new ProblemDetails
        {
            Status = StatusCodes.Status404NotFound,
            Title = "Não Encontrado",
            Detail = n.Message
        })
        {
            StatusCode = StatusCodes.Status404NotFound
        },
        InvalidData id => new ObjectResult(new ProblemDetails
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Má Requisição",
            Detail = id.Message
        })
        {
            StatusCode = StatusCodes.Status400BadRequest
        },
        Conflict c => new ObjectResult(new ProblemDetails
        {
            Status = StatusCodes.Status409Conflict,
            Title = "Conflito",
            Detail = c.Message
        })
        {
            StatusCode = StatusCodes.Status409Conflict
        }
    };

    internal static ulong GetDiscordId(this ClaimsPrincipal user)
    {
        try
        {
            return ulong.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);
        }
        catch
        {
            throw new InvalidOperationException("Invariante quebrada: claim NameIdentifier vazia ou inválida em um usuário autenticado.");
        }
    }
}

[EnableRateLimiting(RateLimiterPolicyName)]
[Authorize]
[Route("tasks")]
[ApiController]
public sealed class TasksController(ITaskService taskService) : ControllerBase
{
    public const string RateLimiterPolicyName = "por-ip";
    
    /// <summary>
    /// Lista paginada (cursor). Use <c>after</c> pra avançar ou <c>before</c> pra voltar.
    /// Sem nenhum dos dois, retorna a primeira página.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<PageResult>> GetTasks([FromQuery] Guid? after, [FromQuery] Guid? before)
    {
        if (after is not null && before is not null)
            return new InvalidData("Informe apenas um entre 'after' e 'before', não os dois.").ToProblemResult();

        var userId = User.GetDiscordId();

        var result = before is not null
            ? await taskService.GetTasksBeforeAsync(userId, before)
            : await taskService.GetTasksAfterAsync(userId, after);

        return result switch
        {
            PageResult p => Ok(p),
            Error e => e.ToProblemResult()
        };
    }

    [HttpGet("count")]
    public async Task<ActionResult> GetTasksCount()
    {
        var userId = User.GetDiscordId();

        var count = await taskService.GetTasksCountAsync(userId);

        return Ok(new { count });
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TaskItemDto>> GetTaskItem(Guid id)
    {
        var userId = User.GetDiscordId();

        var result = await taskService.FindByIdAsync(id, userId);

        return result switch
        {
            TaskItemDto t => Ok(t),
            Error e => e.ToProblemResult()
        };
    }

    [HttpPost]
    public async Task<ActionResult<TaskItemDto>> CreateTaskItem([FromBody] CreateTaskRequest request)
    {
        var userId = User.GetDiscordId();

        var result = await taskService.CreateAsync(userId, request.Description);

        return result switch
        {
            TaskItemDto t => CreatedAtAction(nameof(GetTaskItem), new { id = t.Id }, t),
            Error e => e.ToProblemResult()
        };
    }

    [HttpPatch("{id:guid}")]
    public async Task<ActionResult<TaskItemDto>> UpdateTaskDescription(Guid id, [FromBody] UpdateTaskDescriptionRequest request)
    {
        var userId = User.GetDiscordId();
        
        var result = await taskService.UpdateDescriptionAsync(id, userId, request.Description, request.ExpectedVersion);

        return result switch
        {
            TaskItemDto t => Ok(t),
            Error e => e.ToProblemResult()
        };
    }

    [HttpPost("{id:guid}/complete")]
    public async Task<ActionResult> CompleteTaskItem(Guid id)
    {
        var userId = User.GetDiscordId();

        var result = await taskService.CompleteAsync(id, userId);

        return result switch
        {
            Unit => NoContent(),
            Error e => e.ToProblemResult()
        };
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> DeleteTaskItem(Guid id)
    {
        var userId = User.GetDiscordId();

        var result = await taskService.DeleteAsync(id, userId);

        return result switch
        {
            Unit => NoContent(),
            Error e => e.ToProblemResult()
        };
    }
}