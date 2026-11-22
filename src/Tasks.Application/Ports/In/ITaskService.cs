using Tasks.Application.Tasks;
using Tasks.Domain.Common.Result;

namespace Tasks.Application.Ports.In;

public interface ITaskService
{
    Task<Result<TaskItemDto, Error>> CreateAsync(ulong creatorId, string description);
    Task<Result<TaskItemDto, Error>> FindByIdAsync(Guid taskId, ulong creatorId);
    Task<Result<TaskItemDto, Error>> UpdateDescriptionAsync(Guid taskId, ulong creatorId, string newDescription);
    Task<Result<Unit, Error>> DeleteAsync(Guid taskId, ulong creatorId);
    Task<IReadOnlyList<TaskItemDto>> GetAllUserTasksAsync(ulong creatorId);
}