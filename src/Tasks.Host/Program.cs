using Microsoft.EntityFrameworkCore;
using NetCord;
using NetCord.Hosting.Gateway;
using NetCord.Hosting.Services;
using NetCord.Hosting.Services.ApplicationCommands;
using NetCord.Hosting.Services.ComponentInteractions;
using NetCord.Services.ComponentInteractions;
using Serilog;
using Tasks.Infrastructure;
using Tasks.NetCord.Features.Tasks;
using Tasks.Application.Interfaces;
using Tasks.NetCord.Features.Handlers;

DotNetEnv.Env.Load();

const string botTokenEnvVarName = "Discord:Token";

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;
var services = builder.Services;

config.AddEnvironmentVariables();

services.AddSerilog((_, loggerConfig) => loggerConfig
   .Enrich.FromLogContext()
   .WriteTo.Console()
   .WriteTo.File(
       "logs/logs-.log",
       rollingInterval: RollingInterval.Day,
       retainedFileCountLimit: 30,
       outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss} [{Level:u3}] {Message:lj}{NewLine}{Exception}"));


var botToken = config[botTokenEnvVarName];
var connectionString = config.GetConnectionString("Default");

if (string.IsNullOrWhiteSpace(botToken) || string.IsNullOrWhiteSpace(connectionString)) throw new InvalidOperationException("Impossível iniciar. Alguma variável de ambiente como token do bot ou a connection string default é nula ou vazia.");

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

// query cancelada se demorar mais de 2s
services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString, npgsql => npgsql.CommandTimeout(2)));

services
    .AddScoped<DbHealth>()
    .AddScoped<ITaskService, TasksService>();
    
var host = builder.Build();

using (var scope = host.Services.CreateScope())
{
    var dbHealth = scope.ServiceProvider.GetRequiredService<DbHealth>();

    await dbHealth.MigrateOrDieAsync();
}

host.AddModules(typeof(TasksCommandModule).Assembly);

await host.RunAsync();