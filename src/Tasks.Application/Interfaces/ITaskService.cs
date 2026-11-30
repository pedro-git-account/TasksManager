using Tasks.Application.Types;
using Tasks.Domain;
using Tasks.Domain.Common.Results;

namespace Tasks.Application.Interfaces;

public interface ITaskService
{
    public short PageSize { get; }
    
    Task<Result<TaskItemDto, Error>> CreateAsync(ulong creatorId, string description);
    Task<Result<TaskItemDto, Error>> FindByIdAsync(Guid taskId, ulong creatorId);
    Task<Result<TaskItemDto, Error>> UpdateDescriptionAsync(Guid taskId, ulong creatorId, string newDescription, RowVersion? expectedVersion);
    Task<Result<Unit, Error>> CompleteAsync(Guid taskId, ulong creatorId);
    Task<Result<Unit, Error>> DeleteAsync(Guid taskId, ulong creatorId);
    Task<Result<PageResult, Error>> GetTasksAfterAsync(ulong creatorId, Guid? after);
    Task<Result<PageResult, Error>> GetTasksBeforeAsync(ulong creatorId, Guid? before);
    Task<Result<int, Error>> GetTasksCount(ulong creatorId);
}