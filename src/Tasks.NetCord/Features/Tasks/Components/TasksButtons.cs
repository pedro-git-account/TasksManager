using NetCord.Rest;
using NetCord.Services.ComponentInteractions;
using Tasks.Application.Interfaces;
using Tasks.Application.Types;
using Tasks.Domain.Common.Results;

namespace Tasks.NetCord.Features.Tasks.Components;

public sealed class TasksButtons(ITaskService taskService) : ComponentInteractionModule<ButtonInteractionContext>
{
    [ComponentInteraction(TasksComponentsIds.PanelNextButtonId)]
    public async Task NexButton(ulong userId, string rawGuid)
    {
        await RespondAsync(InteractionCallback.DeferredModifyMessage);
        
        if (!Guid.TryParse(rawGuid, out var afterThisId))
        {
            await ModifyResponseAsync(TasksComponentGenerator.InvalidIdMessage);
            return;
        }

        var takeTasksAfter = await taskService.GetTasksAfterAsync(userId, afterThisId);

        if (takeTasksAfter is Error e)
        {
            await ModifyResponseAsync(msg => msg.Content = e.Message);
            return;
        }
        
        var pageResult = (PageResult)takeTasksAfter.Value;

        if (pageResult.TaskItems.Count < 1)
        {
            await ModifyResponseAsync(msg =>
            {
                msg.Embeds = [TasksComponentGenerator.WithoutTasksPanelEmbed()];
                msg.Content = null;
                msg.Components = null;
            });
            return;
        }

        var takeTasksCount = await taskService.GetTasksCount(userId);

        if (takeTasksCount is Error e2)
        {
            await ModifyResponseAsync(msg => msg.Content = e2.Message);
            return;
        }

        await ModifyResponseAsync(TasksComponentGenerator.GeneratePanel(Context.User.Username, userId, (int)takeTasksCount.Value, [.. pageResult.TaskItems], pageResult.TaskItems[0].Id, pageResult.HasMore ? pageResult.TaskItems[^2].Id : null));
    }

    [ComponentInteraction(TasksComponentsIds.PanelBackButtonId)]
    public async Task BackButton(ulong userId, string rawGuid)
    {
        await RespondAsync(InteractionCallback.DeferredModifyMessage);
        
        if (!Guid.TryParse(rawGuid, out var beforeThisId))
        {
            await ModifyResponseAsync(TasksComponentGenerator.InvalidIdMessage);
            return;
        }

        var takeTasksBefore = await taskService.GetTasksBeforeAsync(userId, beforeThisId);
        
        if (takeTasksBefore is Error e)
        {
            await ModifyResponseAsync(msg => msg.Content = e.Message);
            return;
        }
        
        var pageResult = (PageResult)takeTasksBefore.Value;

        if (pageResult.TaskItems.Count < 1)
        {
            await ModifyResponseAsync(msg =>
            {
                msg.Embeds = [TasksComponentGenerator.WithoutTasksPanelEmbed()];
                msg.Content = null;
                msg.Components = null;
            });
            return;
        }

        var takeTasksCount = await taskService.GetTasksCount(userId);

        if (takeTasksCount is Error e2)
        {
            await ModifyResponseAsync(msg => msg.Content = e2.Message);
            return;
        }
        
        var taskItems = pageResult.TaskItems;

        var tasks = taskItems.Count > taskService.PageSize
            ? taskItems.Skip(1).ToArray()
            : taskItems.ToArray();
        
        await ModifyResponseAsync(TasksComponentGenerator.GeneratePanel(Context.User.Username, userId, (int)takeTasksCount.Value, tasks, pageResult.HasMore ? pageResult.TaskItems[1].Id : null, tasks[^1].Id));
    }
}