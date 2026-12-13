namespace Tasks.Api.Features.Tasks;

public sealed record CreateTaskRequest
{
    public required string Description { get; init; }
};

public sealed record UpdateTaskDescriptionRequest
{
    public required string Description { get; init; }
    public required uint ExpectedVersion { get; init; }
};