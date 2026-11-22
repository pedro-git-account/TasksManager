using System.Runtime.CompilerServices;

namespace Tasks.Domain.Common.Result;

[Union]
public sealed class Result<T> : IUnion
{
    public Result(Ok<T> value) => Value = value;
    public Result(Error value) => Value = value;
    
    public object Value { get; }
}

[Union]
public sealed class Result : IUnion
{
    public Result(Ok value) => Value = value;
    public Result(Error value) => Value = value;
    
    public object Value { get; }
}

[Union]
public sealed class Option<T> : IUnion
{
    public Option(Some<T> value) => Value = value;
    public Option(None value) => Value = value;
    
    public object Value { get; }
}