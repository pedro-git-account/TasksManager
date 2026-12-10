using NetCord;
using NetCord.Rest;
using NetCord.Services.ComponentInteractions;
using Tasks.Application.Interfaces;

namespace Tasks.NetCord.Features.Tasks.Components;

public sealed class TasksMenu(ITaskService taskService) : ComponentInteractionModule<StringMenuInteractionContext>
{
    [ComponentInteraction(TasksComponentsIds.TasksSelectMenuId)]
    public async Task TaskSelectMenu()
    {
        await RespondAsync(InteractionCallback.DeferredModifyMessage);
        
        var selectedTask = Context.SelectedValues[0];

        if (!Guid.TryParse(selectedTask, out var selectedId))
        {
            await FollowupAsync(new InteractionMessageProperties()
                .WithContent("Tarefa não encontrada.")
                .WithFlags(MessageFlags.Ephemeral));
            return;
        }

        var findResult = await taskService.FindByIdAsync(selectedId, Context.User.Id);

        if (!findResult.TryGetResult(out var taskItem, out var findError))
        {
            await FollowupAsync(new InteractionMessageProperties()
                .WithContent(findError.Message)
                .WithFlags(MessageFlags.Ephemeral));
            return;
        }

        await FollowupAsync(new InteractionMessageProperties()
            .WithEmbeds([
                TasksComponentGenerator.TaskEmbed(taskItem, Context.User.Username)
            ])
            .WithComponents([
                new ActionRowProperties([
                    TasksComponentGenerator.CompleteTaskButton(taskItem.Id),
                    TasksComponentGenerator.UpdateTaskButton(taskItem.Id, taskItem.Version),
                    TasksComponentGenerator.DeleteTaskButton(taskItem.Id)
                ])
            ])
            .WithFlags(MessageFlags.Ephemeral)
        );

        // "\u200B" = zero-width space, a mensagem precisa ser atualizada pois no Discord a seleção no menu fica "travada" e o usuário não consegue clicar na mesma opção duas vezes, então o conteúdo é re-renderizado, limpando o componente
        await ModifyResponseAsync(msg => msg.Content = "\u200B");
    }
}