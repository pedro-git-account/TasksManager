using System.Runtime.CompilerServices;

namespace Tasks.Domain.Common.Results;

// union escrita na mão pra ter mais controle sobre NRT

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