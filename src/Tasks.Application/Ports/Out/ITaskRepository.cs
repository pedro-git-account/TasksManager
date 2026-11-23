using Tasks.Domain;
using Tasks.Domain.Common.Result;

namespace Tasks.Application.Ports.Out;

public interface ITaskRepository
{
    Task<Result<TaskItem, Error>> CreateAsync(ulong creatorId, string description);
    Task<Result<TaskItem, Error>> FindByIdAsync(Guid taskId, ulong creatorId);
    Task<Result<TaskItem, Error>> UpdateDescriptionAsync(Guid taskId, ulong creatorId, string newDescription, RowVersion? expectedVersion);
    Task<Result<Unit, Error>> CompleteAsync(Guid taskId, ulong creatorId);
    Task<Result<Unit, Error>> DeleteAsync(Guid taskId, ulong creatorId);
    Task<Result<IReadOnlyList<TaskItem>, Error>> GetAllUserTasksAsync(ulong creatorId);
}