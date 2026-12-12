namespace Tasks.Domain.Common.Results;

public readonly record struct Unit;

public closed record Error(string Message);

public sealed record NotFound(string Message) : Error(Message);
public sealed record InvalidData(string Message) : Error(Message);
public sealed record Conflict(string Message) : Error(Message);