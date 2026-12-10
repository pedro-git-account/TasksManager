using NetCord;
using NetCord.Rest;
using NetCord.Services.ComponentInteractions;
using Tasks.Application.Interfaces;
using Tasks.Domain;
using Tasks.Domain.Common.Results;

namespace Tasks.NetCord.Features.Tasks.Components;

public sealed class TasksModal(ITaskService taskService) : ComponentInteractionModule<ModalInteractionContext>
{
    [ComponentInteraction(TasksComponentsIds.UpdateTaskModalId)]
    public async Task UpdateTaskModal(string rawGuid, uint taskVersion)
    {
        await RespondAsync(InteractionCallback.DeferredModifyMessage);
        
        if (!Guid.TryParse(rawGuid, out var taskId))
        {
            await ModifyResponseAsync(TasksComponentGenerator.InvalidIdMessageOptions);
            return;
        }

        var description = Context.Components
            .OfType<Label>()
            .Select(label => label.Component)
            .OfType<TextInput>()
            .Select(input => input.Value)
            .First();

        var updateTask = await taskService.UpdateDescriptionAsync(taskId, Context.User.Id, description, new RowVersion(taskVersion));

        if (!updateTask.TryGetResult(out var updatedTask, out var error))
        {
            var errorMessage = error is Conflict 
                ? "Essa tarefa já foi modificada, abra uma nova visualização para ver o estado atual." 
                : error.Message;
            
            await FollowupAsync(new InteractionMessageProperties()
                .WithContent(errorMessage)
                .WithFlags(MessageFlags.Ephemeral));
            return;
        }

        await ModifyResponseAsync(TasksComponentGenerator.GenerateTaskView(Context.User.Id, Context.User.Username, updatedTask));

        await FollowupAsync(new InteractionMessageProperties()
            .WithContent("Tarefa atualizada.")
            .WithFlags(MessageFlags.Ephemeral));
    }

    [ComponentInteraction(TasksComponentsIds.CreateTaskModalid)]
    public async Task CreateTaskModal()
    {
        await RespondAsync(InteractionCallback.DeferredMessage(MessageFlags.Ephemeral));
        
        var description = Context.Components
            .OfType<Label>()
            .Select(label => label.Component)
            .OfType<TextInput>()
            .Select(input => input.Value)
            .First();

        var result = await taskService.CreateAsync(Context.User.Id, description);

        if (!result.TryGetResult(out var task, out var error))
        {
            await FollowupAsync(new InteractionMessageProperties()
                .WithContent(error.Message)
                .WithFlags(MessageFlags.Ephemeral));
            return;
        }

        await FollowupAsync(new InteractionMessageProperties()
            .WithContent($"""
                          Tarefa criada com sucesso.
                          
                          Id: `{task.Id}`
                          Descrição: `{task.Description}`
                          """)
            .WithFlags(MessageFlags.Ephemeral));
    }
}