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
        Description = taskItem.Description
    };
}

public sealed class TasksService(ITaskRepository taskRepository) : ITaskService
{
    public async Task<Result<TaskItemDto>> CreateAsync(ulong creatorId, string description)
    {
        if (creatorId is 0) return new InvalidData($"{nameof(creatorId)} não pode ser 0.");
        if (TaskItem.IsDescriptionInvalid(description))
            return new InvalidData(ErrorMessages.InvalidDescriptionLengthMessage);
        
        var result = await taskRepository.CreateAsync(creatorId, description);

        return result switch
        {
            Ok<TaskItem> (var t) => new Ok<TaskItemDto>(t.ToDto()),
            Error e => e
        };
    }

    public async Task<Option<TaskItemDto>> FindByIdAsync(Guid taskId)
    {
        var result = await taskRepository.FindByIdAsync(taskId);

        return result switch
        {
            Some<TaskItem> (var t) => new Some<TaskItemDto>(t.ToDto()),
            None n => n
        };
    }

    public async Task<Result<TaskItemDto>> UpdateDescriptionAsync(Guid taskId, ulong creatorId, string newDescription)
    {
        if (creatorId is 0) return new InvalidData($"{nameof(creatorId)} não pode ser 0.");
        if (TaskItem.IsDescriptionInvalid(newDescription))
            return new InvalidData(ErrorMessages.InvalidDescriptionLengthMessage);

        var result = await taskRepository.UpdateDescriptionAsync(taskId, creatorId, newDescription);

        return result switch
        {
            Ok<TaskItem> (var t) => new Ok<TaskItemDto>(t.ToDto()),
            Error e => e
        };
    }

    public async Task<Result> DeleteAsync(Guid taskId) => await taskRepository.DeleteAsync(taskId);

    public async Task<IReadOnlyList<TaskItemDto>> GetAllUserTasksAsync(ulong creatorId)
    {
        var tasks = await taskRepository.GetAllUserTasksAsync(creatorId);

        return [.. tasks
            .Select(t => new TaskItemDto
            {
                Id = t.Id,
                CreatorId = t.CreatorId,
                IsDone = t.IsDone,
                Description = t.Description
            })];
    }
}