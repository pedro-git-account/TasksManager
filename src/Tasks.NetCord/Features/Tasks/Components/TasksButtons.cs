using NetCord;
using NetCord.Rest;
using NetCord.Services.ComponentInteractions;
using Tasks.Application.Interfaces;
using Tasks.Application.Types;
using Tasks.Domain.Common.Results;

namespace Tasks.NetCord.Features.Tasks.Components;

public sealed class TasksButtons(ITaskService taskService) : ComponentInteractionModule<ButtonInteractionContext>
{
    [ComponentInteraction(TasksComponentsIds.PanelNextButtonId)]
    public async Task NextButton(ulong userId, string rawGuid)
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

        await ModifyResponseAsync(TasksComponentGenerator.GeneratePanel(
            Context.User.Username, userId, (int)takeTasksCount.Value,
            [.. pageResult.TaskItems],
            pageResult.PreviousCursor,
            pageResult.NextCursor));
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
        
        await ModifyResponseAsync(TasksComponentGenerator.GeneratePanel(
            Context.User.Username, userId, (int)takeTasksCount.Value,
            [.. pageResult.TaskItems],
            pageResult.PreviousCursor,
            pageResult.NextCursor));
    }

    [ComponentInteraction(TasksComponentsIds.CompleteTaskButtonId)]
    public async Task CompleteTaskButton(string rawGuid)
    {
        await RespondAsync(InteractionCallback.DeferredModifyMessage);
        
        if (!Guid.TryParse(rawGuid, out var taskId))
        {
            await ModifyResponseAsync(TasksComponentGenerator.InvalidIdMessage);
            return;
        }

        var userId = Context.User.Id;

        var completeTask = await taskService.CompleteAsync(taskId, userId);

        if (completeTask is Error e)
        {
            await FollowupAsync(new InteractionMessageProperties()
                .WithContent(e.Message)
                .WithFlags(MessageFlags.Ephemeral));
            return;
        }

        var findTask = await taskService.FindByIdAsync(taskId, Context.User.Id);

        if (findTask is Error e2)
        {
            await FollowupAsync(new InteractionMessageProperties()
                .WithContent($"A tarefa foi completa, mas ocorreu um erro ao buscar ela novamente para atualizar a mensagem: {e2.Message}")
                .WithFlags(MessageFlags.Ephemeral));
            return;
        }

        var updatedTask = (TaskItemDto)findTask.Value;
        
        await ModifyResponseAsync(msg =>
        {
            msg.Embeds =
            [
                TasksComponentGenerator.TaskEmbed(updatedTask, Context.User.Username)
            ];
            msg.Components =
            [
                new ActionRowProperties([
                    TasksComponentGenerator.CompleteTaskButton(updatedTask.Id),
                    TasksComponentGenerator.UpdateTaskButton(userId, updatedTask.Id, updatedTask.Version),
                    TasksComponentGenerator.DeleteTaskButton(userId, updatedTask.Id)
                ])
            ];
        });

        await FollowupAsync(new InteractionMessageProperties()
            .WithContent("Tarefa completa.")
            .WithFlags(MessageFlags.Ephemeral));
    }
}