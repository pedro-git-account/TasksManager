using NetCord.Services.ApplicationCommands;
using Tasks.Application.Ports.In;
using Tasks.Application.Tasks;
using Tasks.Domain.Common.Result;

namespace Tasks.Adapter.NetCord.Features.Tasks;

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
}