using Tasks.Domain;
using Tasks.Domain.Common.Result;

namespace Tasks.Application.Ports.Out;

public interface ITaskRepository
{
    Task<Result<TaskItem>> CreateAsync(ulong creatorId, string description);
    Task<Option<TaskItem>> FindByIdAsync(Guid taskId);
    Task<Result<TaskItem>> UpdateDescriptionAsync(Guid taskId, ulong creatorId, string newDescription);
    Task<Result> DeleteAsync(Guid taskId);
    Task<IReadOnlyList<TaskItem>> GetAllUserTasksAsync(ulong creatorId);
}