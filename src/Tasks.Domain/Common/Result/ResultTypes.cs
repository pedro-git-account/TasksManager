namespace Tasks.Domain.Common.Result;

public readonly record struct Ok;
public readonly record struct Ok<T>(T Value);
public readonly record struct Some<T>(T Value);

public readonly record struct None;

public closed record Error(string Message = "Ocorreu um erro ao processar a solicitação.");

public sealed record InvalidData(string Message) : Error(Message);
public sealed record Conflict(string Message) : Error(Message);
public sealed record UnexpectedException(string Message) : Error(Message);