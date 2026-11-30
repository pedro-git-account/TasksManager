using Tasks.Domain;

namespace Tasks.Application.Types;

public sealed record TaskItemDto
{
    public Guid Id { get; init; }
    public ulong CreatorId { get; init; }
    public bool IsDone { get; set; }
    public required string Description { get; set; }
    public RowVersion Version { get; init; }
}