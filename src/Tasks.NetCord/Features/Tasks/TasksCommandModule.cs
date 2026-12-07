using NetCord;
using NetCord.Rest;
using NetCord.Services.ApplicationCommands;
using Tasks.Application.Interfaces;
using Tasks.NetCord.Features.Tasks.Components;

namespace Tasks.NetCord.Features.Tasks;

public sealed class TasksCommandModule(ITaskService taskService) : ApplicationCommandModule<ApplicationCommandContext>
{
    [SlashCommand("painel_tarefas", "Abre o painel de tarefas")]
    public async Task PanelTasks()
    {
        await RespondAsync(InteractionCallback.DeferredMessage(MessageFlags.Ephemeral));

        var userId = Context.User.Id;

        var pageResult = await taskService.GetTasksAfterAsync(userId, null);

        if (!pageResult.TryGetResult(out var page, out var pageError))
        {
            await ModifyResponseAsync(msg => msg.Content = pageError.Message);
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
            null,
            page.NextCursor));
    }
    
    [SlashCommand("criar_tarefa_random", "comando temporário pra criar tarefas")]
    public async Task Abcd()
    {
        await RespondAsync(InteractionCallback.DeferredMessage());
        
        for (var i = 1; i <= 30; i++)
        {
            await taskService.CreateAsync(Context.User.Id, $"tarefa {i}");
        }

        await FollowupAsync("Criei 30 tarefas.");
    }
}