using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Tasks.Host;
using Testcontainers.PostgreSql;

namespace Api.Tests;

// fortemente inspirado em código de IA

public class FakeAuth(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, "123456789")], "Teste");
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), "Teste");
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}

public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _db = new PostgreSqlBuilder("postgres:18").Build();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Default", _db.GetConnectionString());
        builder.UseSetting(Program.DiscordClientIdEnvVarName, "1234567890");
        builder.UseSetting(Program.DiscordSecretEnvVarName, "asdfghjkln");
        builder.UseSetting(Program.BotTokenEnvVarName, "MtM-qwerty");
        builder.UseSetting(Program.FrontendUrlEnvVarName, "");

        builder.ConfigureTestServices(services =>
        {
            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = "Teste";
                options.DefaultChallengeScheme = "Teste";
            })
            .AddScheme<AuthenticationSchemeOptions, FakeAuth>("Teste", _ => { });
        });
    }

    public Task InitializeAsync() => _db.StartAsync(); 
    
    async Task IAsyncLifetime.DisposeAsync()
    {
        await DisposeAsync();
        await _db.DisposeAsync();
    }
}