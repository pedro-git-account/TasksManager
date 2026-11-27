namespace Tasks.Domain.Common.Errors;

public static class ErrorMessages
{
    public static readonly string InvalidDescriptionLengthMessage = $"A descrição deve estar entre {TaskItem.MinDescriptionLength} e {TaskItem.MaxDescriptionLength} caracteres.";

    public const string CreatorIdIs0Message = "O id do criador da tarefa não pode ser 0.";
}