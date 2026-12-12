using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace Tasks.Domain.Common.Results;

// union escrita na mão pra ter mais controle sobre NRT e os tipos

[Union]
public sealed class Result<T, TError> : IUnion 
    where T : notnull
    where TError : notnull
{
    public object Value { get; }
    
    public Result(T v)
    {
        ArgumentNullException.ThrowIfNull(v);
        Value = v;
    }
    public Result(TError v)
    {
        ArgumentNullException.ThrowIfNull(v);
        Value = v;
    }

    public bool TryGetResult(
        [MaybeNullWhen(false)] out T resultValue,
        [MaybeNullWhen(true)] out TError resultError)
    {
        if (Value is T value)
        {
            resultValue = value;
            resultError = default;

            return true;
        }

        resultValue = default;
        resultError = (TError)Value;

        return false;
    }

    public T UnwrapResultOrThrow() =>
        Value is T value
            ? value
            : throw new InvalidOperationException($"Unwrap chamado em um Result com erro: {Value}");
}