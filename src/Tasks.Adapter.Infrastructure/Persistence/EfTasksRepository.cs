using Microsoft.EntityFrameworkCore;
using Tasks.Application.Ports.Out;
using Tasks.Domain;
using Tasks.Domain.Common.Result;

namespace Tasks.Adapter.Infrastructure.Persistence;

public sealed class EfTasksRepository(RunSafe runSafe, AppDbContext db) : ITaskRepository
{
    private static string NotFoundTaskMsg(Guid taskId, ulong creatorId) =>
        $"A tarefa com id `{taskId}` pertencente a `{creatorId}` não foi encontrada. Verifique se ela realmente existe ou não foi excluída.";

    public Task<Result<TaskItem, Error>> CreateAsync(ulong creatorId, string description) =>
        runSafe.ExecuteAsync<Result<TaskItem, Error>>(
            async () =>
            {
                var taskItem = new TaskItem(description, creatorId);

                db.TaskItems.Add(taskItem);
                await db.SaveChangesAsync();

                return taskItem;
            }, ex => ex);

    public Task<Result<TaskItem, Error>> FindByIdAsync(Guid taskId, ulong creatorId) =>
        runSafe.ExecuteAsync<Result<TaskItem, Error>>(async () =>
        {
            var taskItem = await db.TaskItems
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == taskId && t.CreatorId == creatorId);

            if (taskItem is null) return new NotFound(NotFoundTaskMsg(taskId, creatorId));

            return taskItem;
        }, ex => ex);

    public Task<Result<TaskItem, Error>> UpdateDescriptionAsync(Guid taskId, ulong creatorId, string newDescription,
        RowVersion? expectedVersion) =>
        runSafe.ExecuteAsync<Result<TaskItem, Error>>(async () =>
        {
            var taskItem = await db.TaskItems.FirstOrDefaultAsync(t => t.Id == taskId && t.CreatorId == creatorId);

            if (taskItem is null) return new NotFound(NotFoundTaskMsg(taskId, creatorId));

            if (taskItem.Description.Equals(newDescription)) return taskItem;

            if (expectedVersion.HasValue)
                db.Entry(taskItem).Property(t => t.Version).OriginalValue = expectedVersion.Value;

            var tryChange = taskItem.ChangeDescription(newDescription);

            if (tryChange is InvalidData i) return i;

            try
            {
                await db.SaveChangesAsync();
                return taskItem;
            }
            catch (DbUpdateConcurrencyException ex)
            {
                var entry = ex.Entries.Single();

                var dbValues = await entry.GetDatabaseValuesAsync();

                if (dbValues is null) return new NotFound(NotFoundTaskMsg(taskId, creatorId));

                return new Conflict($"A descrição da tarefa com id {taskId} já foi alterada, tente novamente.");
            }
        }, ex => ex);

    public Task<Result<Unit, Error>> CompleteAsync(Guid taskId, ulong creatorId) =>
        runSafe.ExecuteAsync<Result<Unit, Error>>(async () =>
        {
            var taskItem = await db.TaskItems.FirstOrDefaultAsync(t => t.Id == taskId && t.CreatorId == creatorId);

            if (taskItem is null) return new NotFound(NotFoundTaskMsg(taskId, creatorId));

            var result = taskItem.Complete();

            await db.SaveChangesAsync();

            return result;
        }, ex => ex);

    public Task<Result<Unit, Error>> DeleteAsync(Guid taskId, ulong creatorId) =>
        runSafe.ExecuteAsync<Result<Unit, Error>>(async () =>
        {
            var affected = await db.TaskItems
                .Where(t => t.Id == taskId && t.CreatorId == creatorId)
                .ExecuteDeleteAsync();

            if (affected is 0) return new NotFound(NotFoundTaskMsg(taskId, creatorId));

            return new Unit();
        }, ex => ex);

    public Task<Result<IReadOnlyList<TaskItem>, Error>> GetAllUserTasksAsync(ulong creatorId) =>
        runSafe.ExecuteAsync<Result<IReadOnlyList<TaskItem>, Error>>(async () =>
        {
            return await db.TaskItems
                .AsNoTracking()
                .Where(t => t.CreatorId == creatorId)
                .ToArrayAsync();
        }, ex => ex);
}