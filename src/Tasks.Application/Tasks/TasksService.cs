using Tasks.Application.Ports.In;
using Tasks.Application.Ports.Out;
using Tasks.Domain;
using Tasks.Domain.Common.Error;
using Tasks.Domain.Common.Result;

namespace Tasks.Application.Tasks;

file static class MapTaskItem
{
    public static TaskItemDto ToDto(this TaskItem taskItem) => new TaskItemDto
    {
        Id = taskItem.Id,
        CreatorId = taskItem.CreatorId,
        IsDone = taskItem.IsDone,
        Description = taskItem.Description,
        Version = taskItem.Version
    };
}

public sealed class TasksService(ITaskRepository taskRepository) : ITaskService
{
    public async Task<Result<TaskItemDto, Error>> CreateAsync(ulong creatorId, string description)
    {
        if (creatorId is 0) return new InvalidData($"{nameof(creatorId)} não pode ser 0.");
        if (TaskItem.IsDescriptionInvalid(description))
            return new InvalidData(ErrorMessages.InvalidDescriptionLengthMessage);

        var result = await taskRepository.CreateAsync(creatorId, description);

        return result switch
        {
            TaskItem t => t.ToDto(),
            Error e => e
        };
    }

    public async Task<Result<TaskItemDto, Error>> FindByIdAsync(Guid taskId, ulong creatorId)
    {
        var result = await taskRepository.FindByIdAsync(taskId, creatorId);

        return result switch
        {
            TaskItem t => t.ToDto(),
            Error e => e
        };
    }

    public async Task<Result<TaskItemDto, Error>> UpdateDescriptionAsync(Guid taskId, ulong creatorId,
        string newDescription, RowVersion? expectedVersion)
    {
        if (creatorId is 0) return new InvalidData($"{nameof(creatorId)} não pode ser 0.");
        if (TaskItem.IsDescriptionInvalid(newDescription))
            return new InvalidData(ErrorMessages.InvalidDescriptionLengthMessage);

        var result = await taskRepository.UpdateDescriptionAsync(taskId, creatorId, newDescription, expectedVersion);

        return result switch
        {
            TaskItem t => t.ToDto(),
            Error e => e
        };
    }

    public Task<Result<Unit, Error>> CompleteAsync(Guid taskId, ulong creatorId) => taskRepository.CompleteAsync(taskId, creatorId);

    public Task<Result<Unit, Error>> DeleteAsync(Guid taskId, ulong creatorId) => taskRepository.DeleteAsync(taskId, creatorId);

    public async Task<Result<IReadOnlyList<TaskItemDto>, Error>> GetAllUserTasksAsync(ulong creatorId)
    {
        var tasks = await taskRepository.GetAllUserTasksAsync(creatorId);

        return tasks switch
        {
            IReadOnlyList<TaskItem> taskItems => taskItems.Select(t => t.ToDto()).ToArray(),
            Error e => e
        };
    }
}