using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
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

public sealed class TasksService(AppDbContext db, IOptions<TasksServiceOptions> options) : ITaskService
{
    public short PageSize { get; init; } = options.Value.PageSize;
    
    private static string NotFoundTaskMsg(Guid taskId) =>
        $"A tarefa com id `{taskId}` não foi encontrada. Verifique se ela realmente existe ou não foi excluída.";
    
    public async Task<Result<TaskItemDto, Error>> CreateAsync(ulong creatorId, string description)
    {
        var creation = TaskItem.Create(description, creatorId);

        if (creation is InvalidData invalid) return invalid;

        var taskItem = creation.UnwrapResultOrThrow();
 
        db.TaskItems.Add(taskItem);
        await db.SaveChangesAsync();

        return taskItem.ToDto();
    }

    public async Task<Result<TaskItemDto, Error>> FindByIdAsync(Guid taskId, ulong creatorId)
    {
        var taskItem = await db.TaskItems
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == taskId && t.CreatorId == creatorId);

        if (taskItem is null) return new NotFound(NotFoundTaskMsg(taskId));

        return taskItem.ToDto();
    }

    public async Task<Result<TaskItemDto, Error>> UpdateDescriptionAsync(Guid taskId, ulong creatorId,
        string newDescription, uint? expectedVersion)
    {
        if (creatorId is 0) return new InvalidData(ErrorMessages.CreatorIdIs0Message);
        if (TaskItem.IsDescriptionInvalid(newDescription))
            return new InvalidData(ErrorMessages.InvalidDescriptionLengthMessage);
        
        var taskItem = await db.TaskItems.FirstOrDefaultAsync(t => t.Id == taskId && t.CreatorId == creatorId);

        if (taskItem is null) return new NotFound(NotFoundTaskMsg(taskId));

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

            if (dbValues is null) return new NotFound(NotFoundTaskMsg(taskId));

            return new Conflict($"A tarefa com id {taskId} foi alterada, tente novamente.");
        }
    }

    public async Task<Result<Unit, Error>> CompleteAsync(Guid taskId, ulong creatorId)
    {
        var query = db.TaskItems.Where(t => t.Id == taskId && t.CreatorId == creatorId);

        var rowsAffected = await query
            .Where(t => !t.IsDone)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.IsDone, true));

        if (rowsAffected == 0 && !await query.AnyAsync()) return new NotFound(NotFoundTaskMsg(taskId));

        return new Unit();
    }

    public async Task<Result<Unit, Error>> DeleteAsync(Guid taskId, ulong creatorId)
    {
        await db.TaskItems
            .Where(t => t.Id == taskId && t.CreatorId == creatorId)
            .ExecuteDeleteAsync();
        
        return new Unit();
    }
    
    /// <summary>
    /// Página seguinte ao <c>after</c>. Sem ele, retorna a primeira página.
    /// </summary>
    public async Task<Result<PageResult, Error>> GetTasksAfterAsync(ulong creatorId, Guid? after)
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
    }

    /// <summary>
    /// Página anterior ao <c>before</c>. Sem ele, retorna a última página.
    /// </summary>
    public async Task<Result<PageResult, Error>> GetTasksBeforeAsync(ulong creatorId, Guid? before)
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
    }

    public Task<int> GetTasksCountAsync(ulong creatorId) => db.TaskItems
        .AsNoTracking()
        .Where(t => t.CreatorId == creatorId)
        .CountAsync();
}