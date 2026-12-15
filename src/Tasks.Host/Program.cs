using Microsoft.EntityFrameworkCore;
using NetCord.Hosting.Services;
using Scalar.AspNetCore;
using Serilog;
using Tasks.Api.Features.Handlers;
using Tasks.Api.Features.JsonConverters;
using Tasks.Api.Features.Login;
using Tasks.Infrastructure;
using Tasks.NetCord.Features.Tasks;
using Tasks.Application.Interfaces;

namespace Tasks.Host;

public class Program
{
    private const string BotTokenEnvVarName = "Discord:Token";
    public const string DiscordSecretEnvVarName = "Discord:ClientSecret";
    public const string DiscordClientIdEnvVarName = "Discord:ClientId";
    public const string FrontendUrlEnvVarName = "Frontend:Url";
    public const string PageSizeConfigName = "PageSize";
    
    public static async Task Main(string[] args)
    {
        var useNetCord = args.Length > 0 && args[0].Equals("netcord", StringComparison.OrdinalIgnoreCase);
        
        DotNetEnv.Env.TraversePath().Load();

        var builder = WebApplication.CreateBuilder(args);
        var config = builder.Configuration;
        var services = builder.Services;

        services.AddSerilog((_, loggerConfig) => loggerConfig
           .Enrich.FromLogContext()
           .WriteTo.Console()
           .WriteTo.File(
               "logs/logs-.log",
               rollingInterval: RollingInterval.Day,
               retainedFileCountLimit: 30,
               outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss} [{Level:u3}] {Message:lj}{NewLine}{Exception}"));

        var botToken = config[BotTokenEnvVarName];
        var discordClientSecret = config[DiscordSecretEnvVarName];
        var discordClientId = config[DiscordClientIdEnvVarName];
        var connectionString = config.GetConnectionString("Default");
        var frontendUrl = config[FrontendUrlEnvVarName];
        var pageSizeStr = config[PageSizeConfigName];
        
        if ((useNetCord && string.IsNullOrWhiteSpace(botToken))
            || string.IsNullOrWhiteSpace(discordClientSecret)
            || string.IsNullOrWhiteSpace(discordClientId)
            || string.IsNullOrWhiteSpace(connectionString)
            || string.IsNullOrWhiteSpace(pageSizeStr))
            throw new InvalidOperationException("Impossível iniciar. Alguma variável de ambiente ou configuração é nula ou vazia.");
        
        if (!short.TryParse(pageSizeStr, out var pageSize) || pageSize < 1) throw new InvalidOperationException("O page size precisa ser um número maior que zero.");
        
        if (useNetCord) services.AddDiscordBot(botToken!);

        services
            .AddProblemDetails()
            .AddExceptionHandler<GlobalExceptionHandler>();
        
        services
            .AddOptions<FrontendOptions>()
            .Configure(options => options.Url = frontendUrl ?? "");

        services
            .AddOptions<TasksServiceOptions>()
            .Configure(options => options.PageSize = pageSize);
        
        // query cancelada se demorar mais de 2s
        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString, npgsql => npgsql.CommandTimeout(2)));

        services
            .AddScoped<DbHealth>()
            .AddScoped<ITaskService, TasksService>();

        services.AddDiscordAuthentication(discordClientSecret, discordClientId);

        if (!string.IsNullOrWhiteSpace(frontendUrl))
        {
            services.AddCors(options => options
                .AddDefaultPolicy(policy => policy
                    .WithOrigins(frontendUrl)
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .AllowCredentials()
                )
            );
        }

        services.AddCustomRateLimiting();
        
        services.AddControllers()
            .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new UlongAsStringConverter()));
        
        services.AddOpenApi();

        var host = builder.Build();

        host.UseExceptionHandler();

        if (host.Environment.IsDevelopment())
        {
            host.MapOpenApi();
            host.MapScalarApiReference();
        }

        using (var scope = host.Services.CreateScope())
        {
            var dbHealth = scope.ServiceProvider.GetRequiredService<DbHealth>();

            await dbHealth.MigrateOrDieAsync();
        }

        if (useNetCord) host.AddModules(typeof(TasksCommandModule).Assembly);

        if (!string.IsNullOrWhiteSpace(frontendUrl)) host.UseCors();

        host.UseAuthentication();
        host.UseAuthorization();

        // OBRIGATÓRIO ser depois de UseAuthentication para separar os limites por usuário
        host.UseRateLimiter();
        
        host.MapControllers();

        await host.RunAsync();
    }
}