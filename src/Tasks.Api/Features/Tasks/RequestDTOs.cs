namespace Tasks.Api.Features.Tasks;

public sealed record CreateTaskRequest(string Description);

public sealed record UpdateTaskDescriptionRequest(string Description, uint? ExpectedVersion);