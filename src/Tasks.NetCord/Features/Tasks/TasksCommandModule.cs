using NetCord;
using NetCord.Rest;
using NetCord.Services.ApplicationCommands;
using Tasks.Application.Interfaces;
using Tasks.Application.Types;
using Tasks.Domain.Common.Results;
using Tasks.NetCord.Features.Tasks.Components;

namespace Tasks.NetCord.Features.Tasks;

public sealed class TasksCommandModule(ITaskService taskService) : ApplicationCommandModule<ApplicationCommandContext>
{
    [SlashCommand("painel_tarefas", "Abre o painel de tarefas")]
    public async Task PanelTasks()
    {
        await RespondAsync(InteractionCallback.DeferredMessage(MessageFlags.Ephemeral));

        var userId = Context.User.Id;

        var takeTasks = await taskService.GetTasksAfterAsync(userId, null);

        if (takeTasks is Error e)
        {
            await ModifyResponseAsync(msg => msg.Content = e.Message);
            return;
        }

        var takeTasksCount = await taskService.GetTasksCount(userId);

        if (takeTasksCount is Error e2)
        {
            await ModifyResponseAsync(msg => msg.Content = e2.Message);
            return;
        }

        var pageResult = (PageResult)takeTasks.Value;
        var tasksCount = (int)takeTasksCount.Value;
        
        await ModifyResponseAsync(TasksComponentGenerator.GeneratePanel(
            Context.User.Username, userId, tasksCount,
            [.. pageResult.TaskItems],
            null,
            pageResult.NextCursor));
    }

    [SlashCommand("criar_tarefa_random", "comando temporário pra criar tarefas")]
    public async Task<string> Abcd()
    {
        for (var i = 1; i <= 30; i++)
        {
            await taskService.CreateAsync(Context.User.Id, $"tarefa {i}");
        }

        return "criei";
    }
}