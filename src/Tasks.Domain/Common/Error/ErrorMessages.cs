namespace Tasks.Domain.Common.Error;

public static class ErrorMessages
{
    public static readonly string InvalidDescriptionLengthMessage = $"A descrição deve estar entre {TaskItem.MinDescriptionLength} e {TaskItem.MaxDescriptionLength} caracteres.";
}