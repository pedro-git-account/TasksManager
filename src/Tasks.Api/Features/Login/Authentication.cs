using System.Security.Claims;
using AspNet.Security.OAuth.Discord;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Tasks.Api.Features.Login;

[Route("auth")]
[ApiController]
public sealed class Authentication(IOptions<FrontendOptions> frontOptions) : ControllerBase
{
    private readonly string _frontUrl = frontOptions.Value.Url;
    
    [HttpGet("login")]
    public ActionResult GetLogin() => Challenge(
            new AuthenticationProperties
            {
                RedirectUri = $"{_frontUrl}/auth/me"
            },
            DiscordAuthenticationDefaults.AuthenticationScheme
        );

    [Authorize]
    [HttpGet("me")]
    public ActionResult GetMe() => Ok(
        new
        {
            id = User.FindFirstValue(ClaimTypes.NameIdentifier),
            name = User.Identity?.Name
        });

    [HttpPost("logout")]
    public ActionResult PostLogout() => SignOut(
        authenticationSchemes: [CookieAuthenticationDefaults.AuthenticationScheme]
        );
}