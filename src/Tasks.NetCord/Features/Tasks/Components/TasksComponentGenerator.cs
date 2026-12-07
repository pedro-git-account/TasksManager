using NetCord;
using NetCord.Rest;
using Tasks.Application.Types;
using Tasks.Domain;

namespace Tasks.NetCord.Features.Tasks.Components;

internal static class TasksComponentGenerator
{
    internal const string InvalidIdMessage = "Ocorreu um erro interno inesperado ao lidar com o id dessa tarefa, o painel provavelmente deve ter algum problema interno, avise os administradores.";
    
    private static EmbedProperties PanelEmbed(string username, int totalCount) => new EmbedProperties()
        .WithTitle($"Tarefas de {username}")
        .WithDescription("A partir do menu de seleção abaixo, você pode escolher uma tarefa para gerenciar.")
        .WithFooter(new EmbedFooterProperties()
            .WithText($"Total de tarefas: {totalCount}"));

    internal static EmbedProperties WithoutTasksPanelEmbed() => new EmbedProperties()
        .WithDescription("Você não possui tarefas ainda, use o comando `/criar_tarefa` para criar uma nova tarefa (se esse comando já existir).");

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
                    .Select(t =>
                        new StringMenuSelectOptionProperties(new string([.. t.Description.Take(99)]), t.Id.ToString())))
            .WithMaxValues(1)
            .WithMinValues(1);
    }

    private static ButtonProperties BackPanelButton(ulong userId, Guid? beforeThis, bool disabled) =>
        new ButtonProperties(
                $"{TasksComponentsIds.PanelBackButtonId}:{userId}:{beforeThis.ToString()}", "Voltar",
                ButtonStyle.Secondary)
            .WithDisabled(disabled);

    private static ButtonProperties NextPanelButton(ulong userId, Guid? afterThis, bool disabled) =>
        new ButtonProperties(
            $"{TasksComponentsIds.PanelNextButtonId}:{userId}:{afterThis.ToString()}", "Continuar",
            ButtonStyle.Secondary).WithDisabled(disabled);

    internal static ButtonProperties CompleteTaskButton(Guid taskId) => new(
        $"{TasksComponentsIds.CompleteTaskButtonId}:{taskId.ToString()}", "Completar Tarefa", ButtonStyle.Success);

    internal static ButtonProperties DeleteTaskButton(ulong userId, Guid taskId) => new(
        $"{TasksComponentsIds.DeleteTaskButtonId}:{userId}:{taskId.ToString()}", "Excluir", ButtonStyle.Danger);

    internal static ButtonProperties UpdateTaskButton(Guid taskId, RowVersion version) => new(
        $"{TasksComponentsIds.UpdateTaskButtonId}:{taskId.ToString()}:{version.Value}", "Atualizar",
        ButtonStyle.Secondary);

    internal static ModalProperties CreateTaskModal(ulong userId) => new(
        $"{TasksComponentsIds.CreateTaskModalid}:{userId}", "Criar Tarefa", [
            new LabelProperties("Descrição",
                new TextInputProperties(TasksComponentsIds.DescriptionInputId, TextInputStyle.Paragraph)
                    .WithMaxLength(TaskItem.MaxDescriptionLength)
                    .WithMinLength(TaskItem.MinDescriptionLength)
                )
        ]);

    internal static ModalProperties UpdateTaskModal(Guid taskId, RowVersion version) =>
        new($"{TasksComponentsIds.UpdateTaskModalId}:{taskId}:{version.Value}", "Atualizar Tarefa", [
            new LabelProperties("Descrição", new TextInputProperties(
                TasksComponentsIds.UpdateDescriptionInputid, 
                TextInputStyle.Paragraph
                )
                .WithMaxLength(TaskItem.MaxDescriptionLength)
                .WithMinLength(TaskItem.MinDescriptionLength)
                .WithRequired()
            )
        ]);

    internal static Action<MessageOptions> GenerateTaskView(ulong userId, string username, TaskItemDto updatedTask) => msg =>
    {
        msg.Embeds =
        [
            TaskEmbed(updatedTask, username)
        ];
        msg.Components =
        [
            new ActionRowProperties([
                CompleteTaskButton(updatedTask.Id),
                UpdateTaskButton(updatedTask.Id, updatedTask.Version),
                DeleteTaskButton(userId, updatedTask.Id)
            ])
        ];
    };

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

    internal static Action<MessageOptions> InvalidIdMessageOptions => msg =>
    {
        msg.Embeds = null;
        msg.Components = null;
        msg.Content =
            "Ocorreu um erro interno inesperado ao lidar com o id dessa tarefa, o painel provavelmente deve ter algum problema interno, avise os administradores.";
    };
}