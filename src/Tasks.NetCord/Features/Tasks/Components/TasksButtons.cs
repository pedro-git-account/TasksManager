using NetCord;
using NetCord.Rest;
using NetCord.Services.ComponentInteractions;
using Tasks.Application.Interfaces;
using Tasks.Domain;

namespace Tasks.NetCord.Features.Tasks.Components;

public sealed class TasksButtons(ITaskService taskService) : ComponentInteractionModule<ButtonInteractionContext>
{
    [ComponentInteraction(TasksComponentsIds.PanelNextButtonId)]
    public async Task NextButton(ulong userId, string rawGuid)
    {
        await RespondAsync(InteractionCallback.DeferredModifyMessage);
        
        if (!Guid.TryParse(rawGuid, out var afterThisId))
        {
            await ModifyResponseAsync(TasksComponentGenerator.InvalidIdMessageOptions);
            return;
        }

        var pageResult = await taskService.GetTasksAfterAsync(userId, afterThisId);

        if (!pageResult.TryGetResult(out var page, out var pageError))
        {
            await ModifyResponseAsync(msg => msg.Content = pageError.Message);
            return;
        }

        if (page.TaskItems.Count < 1)
        {
            await ModifyResponseAsync(msg =>
            {
                msg.Embeds = [TasksComponentGenerator.WithoutTasksPanelEmbed()];
                msg.Content = null;
                msg.Components = null;
            });
            return;
        }

        var countResult = await taskService.GetTasksCount(userId);

        if (!countResult.TryGetResult(out var tasksCount, out var countError))
        {
            await ModifyResponseAsync(msg => msg.Content = countError.Message);
            return;
        }

        await ModifyResponseAsync(TasksComponentGenerator.GeneratePanel(
            Context.User.Username, userId, tasksCount,
            [.. page.TaskItems],
            page.PreviousCursor,
            page.NextCursor));
    }

    [ComponentInteraction(TasksComponentsIds.PanelBackButtonId)]
    public async Task BackButton(ulong userId, string rawGuid)
    {
        await RespondAsync(InteractionCallback.DeferredModifyMessage);
        
        if (!Guid.TryParse(rawGuid, out var beforeThisId))
        {
            await ModifyResponseAsync(TasksComponentGenerator.InvalidIdMessageOptions);
            return;
        }

        var pageResult = await taskService.GetTasksBeforeAsync(userId, beforeThisId);
        
        if (!pageResult.TryGetResult(out var page, out var pageError))
        {
            await ModifyResponseAsync(msg => msg.Content = pageError.Message);
            return;
        }

        if (page.TaskItems.Count < 1)
        {
            await ModifyResponseAsync(msg =>
            {
                msg.Embeds = [TasksComponentGenerator.WithoutTasksPanelEmbed()];
                msg.Content = null;
                msg.Components = null;
            });
            return;
        }

        var countResult = await taskService.GetTasksCount(userId);

        if (!countResult.TryGetResult(out var tasksCount, out var countError))
        {
            await ModifyResponseAsync(msg => msg.Content = countError.Message);
            return;
        }
        
        await ModifyResponseAsync(TasksComponentGenerator.GeneratePanel(
            Context.User.Username, userId, tasksCount,
            [.. page.TaskItems],
            page.PreviousCursor,
            page.NextCursor));
    }

    [ComponentInteraction(TasksComponentsIds.CompleteTaskButtonId)]
    public async Task CompleteTaskButton(string rawGuid)
    {
        await RespondAsync(InteractionCallback.DeferredModifyMessage);
        
        if (!Guid.TryParse(rawGuid, out var taskId))
        {
            await ModifyResponseAsync(TasksComponentGenerator.InvalidIdMessageOptions);
            return;
        }

        var userId = Context.User.Id;

        var completeResult = await taskService.CompleteAsync(taskId, userId);

        if (!completeResult.TryGetResult(out _, out var completeError))
        {
            await FollowupAsync(new InteractionMessageProperties()
                .WithContent(completeError.Message)
                .WithFlags(MessageFlags.Ephemeral));
            return;
        }

        var findResult = await taskService.FindByIdAsync(taskId, userId);

        if (!findResult.TryGetResult(out var updatedTask, out var findError))
        {
            await FollowupAsync(new InteractionMessageProperties()
                .WithContent($"A tarefa foi completa, mas ocorreu um erro ao buscar ela novamente para atualizar a mensagem: {findError.Message}")
                .WithFlags(MessageFlags.Ephemeral));
            return;
        }
        
        await ModifyResponseAsync(TasksComponentGenerator.GenerateTaskView(userId, Context.User.Username, updatedTask));

        await FollowupAsync(new InteractionMessageProperties()
            .WithContent("Tarefa completa.")
            .WithFlags(MessageFlags.Ephemeral));
    }

    [ComponentInteraction(TasksComponentsIds.UpdateTaskButtonId)]
    public async Task UpdateTaskButton(string rawGuid, uint taskVersion)
    {
        if (!Guid.TryParse(rawGuid, out var taskId))
        {
            await RespondAsync(InteractionCallback.Message(TasksComponentGenerator.InvalidIdMessage));
            return;
        }

        await RespondAsync(InteractionCallback.Modal(
            TasksComponentGenerator.UpdateTaskModal(taskId, new RowVersion(taskVersion))
            ));
    }

    [ComponentInteraction(TasksComponentsIds.DeleteTaskButtonId)]
    public async Task DeleteTaskButton(string rawGuid)
    {
        await RespondAsync(InteractionCallback.DeferredModifyMessage);
        
        if (!Guid.TryParse(rawGuid, out var taskId))
        {
            await FollowupAsync(new InteractionMessageProperties()
                .WithContent(TasksComponentGenerator.InvalidIdMessage)
                .WithFlags(MessageFlags.Ephemeral));
            return;
        }

        var result = await taskService.DeleteAsync(taskId, Context.User.Id);

        if (!result.TryGetResult(out _, out var error))
        {
            await FollowupAsync(new InteractionMessageProperties()
                .WithContent(error.Message)
                .WithFlags(MessageFlags.Ephemeral));
            return;
        }

        await ModifyResponseAsync(msg =>
        {
            msg.Content = "Tarefa exclúida.";
        });
    }
}