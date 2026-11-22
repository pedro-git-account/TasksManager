using Tasks.Application.Tasks;
using Tasks.Domain.Common.Result;

namespace Tasks.Application.Ports.In;

public interface ITaskService
{
    Task<Result<TaskItemDto>> CreateAsync(ulong creatorId, string description);
    Task<Option<TaskItemDto>> FindByIdAsync(Guid taskId);
    Task<Result<TaskItemDto>> UpdateDescriptionAsync(Guid taskId, ulong creatorId, string newDescription);
    Task<Result> DeleteAsync(Guid taskId);
    Task<IReadOnlyList<TaskItemDto>> GetAllUserTasksAsync(ulong creatorId);
}