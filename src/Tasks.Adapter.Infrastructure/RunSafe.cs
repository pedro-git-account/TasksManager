using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using Tasks.Domain.Common.Result;

namespace Tasks.Adapter.Infrastructure;

public sealed class RunSafe(ILogger<RunSafe> logger)
{
    public async Task<TResult> ExecuteAsync<TResult>(Func<Task<TResult>> method, Func<UnexpectedException, TResult> resultOnError, 
        [CallerMemberName] string callerName = "")
    {
        try
        {
            return await method();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Ocorreu um erro inesperado ao executar {CallerName}", callerName);
            return resultOnError(new UnexpectedException());
        }
    }
}