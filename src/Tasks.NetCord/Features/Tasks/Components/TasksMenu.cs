using NetCord;
using NetCord.Rest;
using NetCord.Services.ComponentInteractions;
using Tasks.Application.Interfaces;
using Tasks.Application.Types;
using Tasks.Domain.Common.Results;

namespace Tasks.NetCord.Features.Tasks.Components;

public sealed class TasksMenu(ITaskService taskService) : ComponentInteractionModule<StringMenuInteractionContext>
{
    [ComponentInteraction(TasksComponentsIds.TasksSelectMenuId)]
    public async Task TaskSelectMenu()
    {
        await RespondAsync(InteractionCallback.DeferredMessage(MessageFlags.Ephemeral));
        
        var selectedTask = Context.SelectedValues[0];

        if (!Guid.TryParse(selectedTask, out var selectedId))
        {
            await FollowupAsync(new InteractionMessageProperties().WithContent("Tarefa não encontrada."));
            return;
        }

        var findTask = await taskService.FindByIdAsync(selectedId, Context.User.Id);

        if (findTask is Error e)
        {
            await FollowupAsync(new InteractionMessageProperties().WithContent(e.Message));
            return;
        }

        var taskItem = (TaskItemDto)findTask.Value;

        await FollowupAsync(new InteractionMessageProperties().WithEmbeds([
                TasksComponentGenerator.TaskEmbed(taskItem, Context.User.Username)
            ])
            .WithComponents([
                new ActionRowProperties([
                    TasksComponentGenerator.CompleteTaskButton(taskItem.Id),
                    TasksComponentGenerator.UpdateTaskButton(Context.User.Id, taskItem.Id, taskItem.Version),
                    TasksComponentGenerator.DeleteTaskButton(Context.User.Id, taskItem.Id)
                ])
            ])
        );
    }
}