using System.Text;
using NetCord.Rest;
using NetCord.Services.ApplicationCommands;
using Tasks.Application.Interfaces;
using Tasks.Application.Tasks;
using Tasks.Domain.Common.Results;
using Tasks.NetCord.Features.Tasks.Components;

namespace Tasks.NetCord.Features.Tasks;

public sealed class TasksCommandModule(ITaskService taskService) : ApplicationCommandModule<ApplicationCommandContext>
{
    private const string InvalidTaskIdMessage = "O id informado não é válido. Copie o id exatamente como foi mostrado ao criar a tarefa.";

    private static bool TryParseTaskId(string raw, out Guid taskId) => Guid.TryParse(raw.Trim(), out taskId);

    [SlashCommand("criar_tarefa", "Cria uma tarefa vinculada a você.")]
    public async Task<string> CreateTask(
        [SlashCommandParameter(Name = "descricao", Description = "A descrição da sua tarefa.")]
        string description)
    {
        var result = await taskService.CreateAsync(Context.User.Id, description);

        return result switch
        {
            TaskItemDto t => $"""
                              Tarefa criada.

                              Id: `{t.Id}`
                              Descrição: `{t.Description}`
                              """,
            Error e => e.Message
        };
    }

    [SlashCommand("buscar_tarefa", "Mostra os detalhes de uma tarefa sua.")]
    public async Task<string> FindTask(
        [SlashCommandParameter(Name = "id", Description = "O id da tarefa.")]
        string rawTaskId)
    {
        if (!TryParseTaskId(rawTaskId, out var taskId)) return InvalidTaskIdMessage;

        var result = await taskService.FindByIdAsync(taskId, Context.User.Id);

        return result switch
        {
            TaskItemDto t => $"""
                              Id: `{t.Id}`
                              Descrição: `{t.Description}`
                              Status: {(t.IsDone ? "Concluída" : "Pendente")}
                              """,
            Error e => e.Message
        };
    }

    [SlashCommand("atualizar_tarefa", "Altera a descrição de uma tarefa sua.")]
    public async Task<string> UpdateTask(
        [SlashCommandParameter(Name = "id", Description = "O id da tarefa.")]
        string rawTaskId,
        [SlashCommandParameter(Name = "nova_descricao", Description = "A nova descrição da tarefa.")]
        string newDescription)
    {
        if (!TryParseTaskId(rawTaskId, out var taskId)) return InvalidTaskIdMessage;
        
        var result = await taskService.UpdateDescriptionAsync(taskId, Context.User.Id, newDescription, null);

        return result switch
        {
            TaskItemDto t => $"""
                              Tarefa atualizada.

                              Id: `{t.Id}`
                              Descrição: `{t.Description}`
                              """,
            Error e => e.Message
        };
    }

    [SlashCommand("concluir_tarefa", "Marca uma tarefa sua como concluída.")]
    public async Task<string> CompleteTask(
        [SlashCommandParameter(Name = "id", Description = "O id da tarefa.")]
        string rawTaskId)
    {
        if (!TryParseTaskId(rawTaskId, out var taskId)) return InvalidTaskIdMessage;

        var result = await taskService.CompleteAsync(taskId, Context.User.Id);

        return result switch
        {
            Unit => $"Tarefa `{taskId}` concluída.",
            Error e => e.Message
        };
    }

    [SlashCommand("excluir_tarefa", "Exclui uma tarefa sua.")]
    public async Task<string> DeleteTask(
        [SlashCommandParameter(Name = "id", Description = "O id da tarefa.")]
        string rawTaskId)
    {
        if (!TryParseTaskId(rawTaskId, out var taskId)) return InvalidTaskIdMessage;

        var result = await taskService.DeleteAsync(taskId, Context.User.Id);

        return result switch
        {
            Unit => $"Tarefa `{taskId}` excluída.",
            Error e => e.Message
        };
    }

    // função e comando de listagem temporários
    
    private static string TempFormat(IEnumerable<TaskItemDto> taskItemDtos)
    {
        var sb = new StringBuilder();

        foreach (var taskItem in taskItemDtos)
        {
            sb.Append($"""
                       Id: `{taskItem.Id}`
                       Já foi feita: {(taskItem.IsDone ? "Sim" : "Não")}
                       Descrição: {taskItem.Description}
                       
                       """);
        }

        return sb.ToString();
    }

    [SlashCommand("listar_tarefas", "Lista suas tarefas.")]
    public async Task<string> ListTask(
        [SlashCommandParameter(Name = "id", Description = "O id da tarefa.")]
        string rawTaskId = "")
    {
        var taskId = Guid.Empty;
        
        if (rawTaskId != "" && !TryParseTaskId(rawTaskId, out taskId)) return InvalidTaskIdMessage;

        Result<IReadOnlyList<TaskItemDto>, Error> list;
        
        if (rawTaskId == "") list = await taskService.GetTasksAfterAsync(Context.User.Id, null);
        else list = await taskService.GetTasksAfterAsync(Context.User.Id, taskId);

        return list switch
        {
            IReadOnlyList<TaskItemDto> { Count: 0 } => "Você não possui tarefas pra listar ou não há tarefas depois dessa.",
            IReadOnlyList<TaskItemDto> taskItemDtos => TempFormat(taskItemDtos),
            Error e => e.Message
        };
    }
    
    [SlashCommand("listar_tarefas_antes", "Lista suas tarefas antes de uma específa.")]
    public async Task<string> ListTaskBefore(
        [SlashCommandParameter(Name = "id", Description = "O id da tarefa.")]
        string rawTaskId = "")
    {
        var taskId = Guid.Empty;
        
        if (rawTaskId != "" && !TryParseTaskId(rawTaskId, out taskId)) return InvalidTaskIdMessage;

        Result<IReadOnlyList<TaskItemDto>, Error> list;
        
        if (rawTaskId == "") list = await taskService.GetTasksBeforeAsync(Context.User.Id, null);
        else list = await taskService.GetTasksBeforeAsync(Context.User.Id, taskId);

        return list switch
        {
            IReadOnlyList<TaskItemDto> { Count: 0 } => "Você não possui tarefas pra listar ou não há tarefas antes dessa.",
            IReadOnlyList<TaskItemDto> taskItemDtos => TempFormat(taskItemDtos),
            Error e => e.Message
        };
    }
    
    // algum dia o painel real fica pronto T-T

    [SlashCommand("painel_tarefas", "Abre o painel de tarefas")]
    public async Task PanelTasks()
    {
        await RespondAsync(InteractionCallback.DeferredMessage());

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

        TaskItemDto[] tasks = [.. (IReadOnlyList<TaskItemDto>)takeTasks.Value];
        var tasksCount = (int)takeTasksCount.Value;

        await ModifyResponseAsync(msg =>
        {
            msg.Embeds =
            [
                tasks.Length > 0
                    ? TasksComponentGenerator.PanelEmbed(Context.User.Username, tasksCount)
                    : TasksComponentGenerator.WithoutTasksPanelEmbed()
            ];
            msg.Components = [TasksComponentGenerator.PanelSelectMenu(userId, tasks), new ActionRowProperties()
                .WithComponents([
                    TasksComponentGenerator.BackPanelButton(userId, null, true),
                    TasksComponentGenerator.CreateTaskButton(userId),
                    tasks.Length > 25 ? TasksComponentGenerator.NextPanelButton(userId, tasks.Last().Id, false) : TasksComponentGenerator.NextPanelButton(userId, null, true)
                ])];
        });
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