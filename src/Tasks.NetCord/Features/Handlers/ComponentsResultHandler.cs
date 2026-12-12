using Microsoft.Extensions.Logging;
using NetCord;
using NetCord.Gateway;
using NetCord.Hosting.Services.ComponentInteractions;
using NetCord.Rest;
using NetCord.Services;
using NetCord.Services.ComponentInteractions;

namespace Tasks.NetCord.Features.Handlers;

public sealed class ComponentsResultHandler<TContext> : IComponentInteractionResultHandler<TContext> where TContext : IComponentInteractionContext
{
    public async ValueTask HandleResultAsync(
        IExecutionResult result, 
        TContext context, 
        GatewayClient? client, 
        ILogger logger,
        IServiceProvider services)
    {
        if (result is not IFailResult failResult) return;

        var errorMessage = failResult.Message;

        if (failResult is IExceptionResult exceptionResult)
        {
            logger.LogError(exceptionResult.Exception, "Ocorreu um erro inesperado no componente com id {ComponentId}", context.Interaction.Data.CustomId);

            errorMessage = "Ocorreu um erro interno inesperado ao responder à solicitação, contate os administradores.";
        }

        var reply = new InteractionMessageProperties()
            .WithContent(errorMessage)
            .WithFlags(MessageFlags.Ephemeral);

        try
        {
            await context.Interaction.SendResponseAsync(InteractionCallback.Message(reply));
        }
        catch
        {
            try
            {
                await context.Interaction.SendFollowupMessageAsync(reply);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Ocorreu um erro inesperado ao tentar responder à interação com a mensagem de erro.");
            }
        }
    }
}