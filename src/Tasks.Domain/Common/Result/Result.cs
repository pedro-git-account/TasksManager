using System.Runtime.CompilerServices;

namespace Tasks.Domain.Common.Result;

[Union]
public sealed class Result<T, TError> : IUnion 
    where T : notnull
    where TError : notnull
{
    public Result(T value)
    {
        ArgumentNullException.ThrowIfNull(value);
        Value = value;
    }
    public Result(TError value)
    {
        ArgumentNullException.ThrowIfNull(value);
        Value = value;
    }
    
    public object Value { get; }
}