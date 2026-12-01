namespace Tasks.Application.Types;

public sealed record PageResult
{
    public required IReadOnlyList<TaskItemDto> TaskItems { get; init; }
    public required bool HasMore { get; init; }
    public required Guid? PreviousCursor { get; init; }
    public required Guid? NextCursor { get; init; }
}