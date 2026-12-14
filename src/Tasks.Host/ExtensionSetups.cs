using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.Cookies;
using NetCord;
using NetCord.Hosting.Gateway;
using NetCord.Hosting.Services.ApplicationCommands;
using NetCord.Hosting.Services.ComponentInteractions;
using NetCord.Services.ComponentInteractions;
using Tasks.Api.Features.Tasks;
using Tasks.NetCord.Features.Handlers;

namespace Tasks.Host;

public static class ExtensionSetups
{
    internal static void AddDiscordBot(this IServiceCollection services, string botToken)
    {
        services
            .AddDiscordGateway(options =>
            {
                options.Token = botToken;
            })
            .AddApplicationCommands(options =>
            {
                options.ResultHandler = new SlashCommandsResultHandler();
            })
            .AddComponentInteractions<ButtonInteraction, ButtonInteractionContext>(options =>
            {
                options.ResultHandler = new ComponentsResultHandler<ButtonInteractionContext>();
            })
            .AddComponentInteractions<StringMenuInteraction, StringMenuInteractionContext>(options =>
            {
                options.ResultHandler = new ComponentsResultHandler<StringMenuInteractionContext>();
            })
            .AddComponentInteractions<ModalInteraction, ModalInteractionContext>(options =>
            {
                options.ResultHandler = new ComponentsResultHandler<ModalInteractionContext>();
            });
    }

    internal static void AddDiscordAuthenticatioon(this IServiceCollection services, string discordClientSecret, string discordClientId)
    {
        services
            .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Cookie.SameSite = SameSiteMode.Lax;

                options.Events.OnRedirectToLogin = ctx =>
                {
                    ctx.Response.StatusCode = 401;
                    return Task.CompletedTask;
                };

                options.Events.OnRedirectToAccessDenied = ctx =>
                {
                    ctx.Response.StatusCode = 403;
                    return Task.CompletedTask;
                };
            })
            .AddDiscord(options =>
            {
                options.ClientSecret = discordClientSecret;
                options.ClientId = discordClientId;

                options.CorrelationCookie.SameSite = SameSiteMode.Lax;
                options.CorrelationCookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            });

        services.AddAuthorization();
    }

    internal static void AddCustomRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.AddPolicy(TasksController.RateLimiterPolicyName, context => RateLimitPartition.GetSlidingWindowLimiter(
                partitionKey: context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                factory: _ => new SlidingWindowRateLimiterOptions
                {
                    PermitLimit = 30,
                    QueueLimit = 0,
                    Window = TimeSpan.FromSeconds(30),
                    SegmentsPerWindow = 4
                }));
        });
    }
}