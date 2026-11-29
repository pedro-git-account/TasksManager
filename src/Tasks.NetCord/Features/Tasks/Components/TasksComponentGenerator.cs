using NetCord;
using NetCord.Rest;
using Tasks.Application.Tasks;

namespace Tasks.NetCord.Features.Tasks.Components;

internal static class TasksComponentGenerator
{
    internal static EmbedProperties PanelEmbed(string username, int totalCount) => new EmbedProperties()
        .WithTitle($"Tarefas de {username}")
        .WithDescription("A partir do menu de seleção abaixo, você pode escolher uma tarefa para gerenciar.")
        .WithFooter(new EmbedFooterProperties()
            .WithText($"Total de matérias: {totalCount}"));

    internal static EmbedProperties WithoutTasksPanelEmbed() => new EmbedProperties()
        .WithDescription("Você não possui tarefas ainda, use o botão de criar abaixo para criar uma nova tarefa.");

    // o Discord só aceita até 25 opções, o método pega somente até 25 para não bugar
    internal static StringMenuProperties PanelSelectMenu(ulong userId, TaskItemDto[] tasks)
    {
        if (tasks.Length < 1)
            return new StringMenuProperties("noId", [
                new StringMenuSelectOptionProperties("Sem opções.", "noValue")
            ]).WithDisabled();
        
        return new ($"{TasksComponentsIds.TasksSelectMenuId}:{userId}",
            tasks
                .Take(25)
                .Select(t => new StringMenuSelectOptionProperties(new string([.. t.Description.Take(99)]), t.Id.ToString()))
        );
    }

    internal static ButtonProperties BackPanelButton(ulong userId, Guid? beforeThis, bool disabled) => new ButtonProperties(
        $"{TasksComponentsIds.PanelBackButtonId}:{userId}:{beforeThis.ToString()}", "Voltar", ButtonStyle.Secondary).WithDisabled(disabled);
    
    internal static ButtonProperties NextPanelButton(ulong userId, Guid? afterThis, bool disabled) => new ButtonProperties(
        $"{TasksComponentsIds.PanelNextButtonId}:{userId}:{afterThis.ToString()}", "Continuar", ButtonStyle.Secondary).WithDisabled(disabled);

    internal static ButtonProperties CreateTaskButton(ulong userId) =>
        new ($"{TasksComponentsIds.CreateTaskButtonId}:{userId}", "Criar", ButtonStyle.Primary);

    internal static ButtonProperties DeleteTaskButton(ulong userId, Guid? taskId) => new (
        $"{TasksComponentsIds.DeleteTaskButtonId}:{userId}:{taskId.ToString()}", "Excluir", ButtonStyle.Danger);

    internal static ButtonProperties UpdateTaskButton(ulong userId, Guid taskId) => new($"{TasksComponentsIds.UpdateTaskButtonId}:{userId}:{taskId.ToString()}", "Atualizar", ButtonStyle.Secondary);

    internal static ModalProperties CreateTaskModal(ulong userId) => new(
        $"{TasksComponentsIds.CreateTaskModalid}:{userId}", "Criar Tarefa", [
            new LabelProperties("Descrição", new TextInputProperties(TasksComponentsIds.DescriptionInputId, TextInputStyle.Paragraph))
        ]);
}