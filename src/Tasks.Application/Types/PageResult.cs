namespace Tasks.Application.Types;

public sealed record PageResult
{
    public required IReadOnlyList<TaskItemDto> TaskItems { get; init; }
    public required bool HasMore { get; init; }
}