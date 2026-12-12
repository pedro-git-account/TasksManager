using Microsoft.EntityFrameworkCore;
using Tasks.Application.Interfaces;
using Tasks.Domain;
using Tasks.Domain.Common.Errors;
using Tasks.Domain.Common.Results;
using Tasks.Application.Types;

namespace Tasks.Infrastructure;

file static class MapTaskItem
{
    public static TaskItemDto ToDto(this TaskItem taskItem) => new()
    {
        Id = taskItem.Id,
        CreatorId = taskItem.CreatorId,
        IsDone = taskItem.IsDone,
        Description = taskItem.Description,
        Version = taskItem.Version
    };
}

public sealed class TasksService(AppDbContext db, RunSafe runSafe) : ITaskService
{
    public short PageSize => 25;
    
    private static string NotFoundTaskMsg(Guid taskId, ulong creatorId) =>
        $"A tarefa com id `{taskId}` pertencente ao usuário com id `{creatorId}` não foi encontrada. Verifique se ela realmente existe ou não foi excluída.";
    
    public async Task<Result<TaskItemDto, Error>> CreateAsync(ulong creatorId, string description)
    {
        var creation = TaskItem.Create(description, creatorId);

        if (creation is InvalidData invalid) return invalid;

        var taskItem = creation.UnwrapResultOrThrow();
 
        return await runSafe.ExecuteAsync<Result<TaskItemDto, Error>>(
            async () =>
            {
                db.TaskItems.Add(taskItem);
                await db.SaveChangesAsync();

                return taskItem.ToDto();
            }, ex => ex);
    }

    public Task<Result<TaskItemDto, Error>> FindByIdAsync(Guid taskId, ulong creatorId) => runSafe.ExecuteAsync<Result<TaskItemDto, Error>>(async () =>
        {
            var taskItem = await db.TaskItems
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == taskId && t.CreatorId == creatorId);

            if (taskItem is null) return new NotFound(NotFoundTaskMsg(taskId, creatorId));

            return taskItem.ToDto();
        }, ex => ex);

    public async Task<Result<TaskItemDto, Error>> UpdateDescriptionAsync(Guid taskId, ulong creatorId,
        string newDescription, RowVersion? expectedVersion)
    {
        if (creatorId is 0) return new InvalidData(ErrorMessages.CreatorIdIs0Message);
        if (TaskItem.IsDescriptionInvalid(newDescription))
            return new InvalidData(ErrorMessages.InvalidDescriptionLengthMessage);
        
        return await runSafe.ExecuteAsync<Result<TaskItemDto, Error>>(async () =>
        {
            var taskItem = await db.TaskItems.FirstOrDefaultAsync(t => t.Id == taskId && t.CreatorId == creatorId);

            if (taskItem is null) return new NotFound(NotFoundTaskMsg(taskId, creatorId));

            if (taskItem.Description.Equals(newDescription)) return taskItem.ToDto();

            if (expectedVersion.HasValue)
                db.Entry(taskItem).Property(t => t.Version).OriginalValue = expectedVersion.Value;

            var tryChange = taskItem.ChangeDescription(newDescription);

            if (tryChange is InvalidData i) return i;

            try
            {
                await db.SaveChangesAsync();
                return taskItem.ToDto();
            }
            catch (DbUpdateConcurrencyException ex)
            {
                var entry = ex.Entries.Single();

                var dbValues = await entry.GetDatabaseValuesAsync();

                if (dbValues is null) return new NotFound(NotFoundTaskMsg(taskId, creatorId));

                return new Conflict($"A tarefa com id {taskId} foi alterada, tente novamente.");
            }
        }, ex => ex);
    }

    public Task<Result<Unit, Error>> CompleteAsync(Guid taskId, ulong creatorId) =>
        runSafe.ExecuteAsync<Result<Unit, Error>>(async () =>
        {
            var taskItem = await db.TaskItems.FirstOrDefaultAsync(t => t.Id == taskId && t.CreatorId == creatorId);

            if (taskItem is null) return new NotFound(NotFoundTaskMsg(taskId, creatorId));

            var result = taskItem.Complete();

            await db.SaveChangesAsync();

            return result;
        }, ex => ex);

    public Task<Result<Unit, Error>> DeleteAsync(Guid taskId, ulong creatorId) => runSafe.ExecuteAsync<Result<Unit, Error>>(async () =>
    {
        await db.TaskItems
            .Where(t => t.Id == taskId && t.CreatorId == creatorId)
            .ExecuteDeleteAsync();
        
        return new Unit();
    }, ex => ex);
    
    // pegar N itens + 1 é um truque pra saber se existe página antes ou após
    public Task<Result<PageResult, Error>> GetTasksAfterAsync(ulong creatorId, Guid? after) => runSafe.ExecuteAsync<Result<PageResult, Error>>(async () =>
    {
        var query = after.HasValue
            ? db.TaskItems.FromSql($"""SELECT *, xmin FROM "TaskItems" WHERE "Id" > {after.Value}""")
            : db.TaskItems;

        var itens = await query
            .AsNoTracking()
            .Where(t => t.CreatorId == creatorId)
            .OrderBy(t => t.Id)
            .Take(PageSize + 1)
            .ToListAsync();

        Guid? previousCursor;

        if (after is null) previousCursor = null;
        else previousCursor = itens.Count > 0 ? itens.First().Id : null;
        
        return new PageResult
        {
            TaskItems = itens.Count > PageSize ? itens.SkipLast(1).Select(t => t.ToDto()).ToArray() : itens.Select(t => t.ToDto()).ToArray(),
            HasMore = itens.Count > PageSize,
            PreviousCursor = previousCursor,
            NextCursor = itens.Count > PageSize ? itens[^2].Id : null
        };
    }, ex => ex);

    public Task<Result<PageResult, Error>> GetTasksBeforeAsync(ulong creatorId, Guid? before) => runSafe.ExecuteAsync<Result<PageResult, Error>>(async () =>
        {
            var query = before.HasValue
                ? db.TaskItems.FromSql($"""SELECT *, xmin FROM "TaskItems" WHERE "Id" < {before.Value}""")
                : db.TaskItems;

            var itens = await query
                .AsNoTracking()
                .Where(t => t.CreatorId == creatorId)
                .OrderByDescending(t => t.Id)
                .Take(PageSize + 1)
                .ToListAsync();

            // lista invertida pra ficar no mesmo sentido da listagem com >
            itens.Reverse();

            Guid? nextCursor;

            if (before is null) nextCursor = null;
            else nextCursor = itens.Count > 0 ? itens[^1].Id : null;

            return new PageResult
            {
                TaskItems = itens.Count > PageSize ? itens.Skip(1).Select(t => t.ToDto()).ToArray() : itens.Select(t => t.ToDto()).ToArray(),
                HasMore = itens.Count > PageSize,
                PreviousCursor = itens.Count > PageSize ? itens[1].Id : null,
                NextCursor = nextCursor
            };
        }, ex => ex);

    public Task<Result<int, Error>> GetTasksCount(ulong creatorId) => runSafe.ExecuteAsync<Result<int, Error>>(
        async () => await db.TaskItems
            .AsNoTracking()
            .Where(t => t.CreatorId == creatorId)
            .CountAsync(),
        ex => ex);
}