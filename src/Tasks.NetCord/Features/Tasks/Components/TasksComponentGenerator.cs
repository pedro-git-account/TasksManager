using NetCord;
using NetCord.Rest;
using Tasks.Application.Types;
using Tasks.Domain;

namespace Tasks.NetCord.Features.Tasks.Components;

internal static class TasksComponentGenerator
{
    private static EmbedProperties PanelEmbed(string username, int totalCount) => new EmbedProperties()
        .WithTitle($"Tarefas de {username}")
        .WithDescription("A partir do menu de seleção abaixo, você pode escolher uma tarefa para gerenciar.")
        .WithFooter(new EmbedFooterProperties()
            .WithText($"Total de tarefas: {totalCount}"));

    internal static EmbedProperties WithoutTasksPanelEmbed() => new EmbedProperties()
        .WithDescription("Você não possui tarefas ainda, use o botão de criar abaixo para criar uma nova tarefa.");

    internal static EmbedProperties TaskEmbed(TaskItemDto task, string username) => new EmbedProperties()
        .WithTitle($"Tarefa de {username}")
        .WithDescription($"""
                          Foi completa: `{(task.IsDone ? "Sim" : "Não")}`
                          Descrição da tarefa: `{task.Description}`
                          """);

    // o Discord só aceita até 25 opções, o método pega somente até 25 para não bugar
    private static StringMenuProperties PanelSelectMenu(TaskItemDto[] tasks)
    {
        if (tasks.Length < 1)
            return new StringMenuProperties("noId", [
                new StringMenuSelectOptionProperties("Sem opções.", "noValue")
            ]).WithDisabled();
        
        return new StringMenuProperties($"{TasksComponentsIds.TasksSelectMenuId}",
            tasks
                .Take(25)
                .Select(t => new StringMenuSelectOptionProperties(new string([.. t.Description.Take(99)]), t.Id.ToString())))
            .WithMaxValues(1)
            .WithMinValues(1);
    }

    private static ButtonProperties BackPanelButton(ulong userId, Guid? beforeThis, bool disabled) => new ButtonProperties(
        $"{TasksComponentsIds.PanelBackButtonId}:{userId}:{beforeThis.ToString()}", "Voltar", ButtonStyle.Secondary).WithDisabled(disabled);
    
    private static ButtonProperties NextPanelButton(ulong userId, Guid? afterThis, bool disabled) => new ButtonProperties(
        $"{TasksComponentsIds.PanelNextButtonId}:{userId}:{afterThis.ToString()}", "Continuar", ButtonStyle.Secondary).WithDisabled(disabled);

    internal static ButtonProperties CompleteTaskButton(Guid taskId) => new($"{TasksComponentsIds.CompleteTaskButtonId}:{taskId.ToString()}", "Completar Tarefa", ButtonStyle.Success);
    
    internal static ButtonProperties DeleteTaskButton(ulong userId, Guid taskId) => new (
        $"{TasksComponentsIds.DeleteTaskButtonId}:{userId}:{taskId.ToString()}", "Excluir", ButtonStyle.Danger);

    internal static ButtonProperties UpdateTaskButton(ulong userId, Guid taskId, RowVersion version) => new($"{TasksComponentsIds.UpdateTaskButtonId}:{userId}:{taskId.ToString()}:{version.Value}", "Atualizar", ButtonStyle.Secondary);

    internal static ModalProperties CreateTaskModal(ulong userId) => new(
        $"{TasksComponentsIds.CreateTaskModalid}:{userId}", "Criar Tarefa", [
            new LabelProperties("Descrição", new TextInputProperties(TasksComponentsIds.DescriptionInputId, TextInputStyle.Paragraph))
        ]);

    internal static Action<MessageOptions> GeneratePanel(string username, ulong userId, int tasksCount,
        TaskItemDto[] tasks, Guid? beforeThis, Guid? afterThis) => msg =>
    {
        msg.Embeds =
        [
            tasks.Length > 0
                ? PanelEmbed(username, tasksCount)
                : WithoutTasksPanelEmbed()
        ];
        msg.Components =
        [
            PanelSelectMenu(tasks), new ActionRowProperties()
                .WithComponents([
                    BackPanelButton(userId, beforeThis, beforeThis == null),
                    NextPanelButton(userId, afterThis, afterThis == null)
                ])
        ];
    };

    internal static Action<MessageOptions> InvalidIdMessage => msg =>
    {
        msg.Embeds = null;
        msg.Components = null;
        msg.Content =
            "Ocorreu um erro interno inesperado ao lidar com o id dessa tarefa, o painel provavelmente deve ter algum problema interno, avise os administradores.";
    };
}