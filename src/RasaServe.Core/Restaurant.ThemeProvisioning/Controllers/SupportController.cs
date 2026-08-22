using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using OrchardCore.Environment.Shell;

using Restaurant.ThemeProvisioning.Configuration;
using Restaurant.ThemeProvisioning.Services;

namespace Restaurant.ThemeProvisioning.Controllers;

/// <summary>
/// The tenant side of a platform support session: redeems a signed token minted by the marketing
/// tenant and opens a short, read-only admin session.
/// </summary>
[AllowAnonymous]
public sealed class SupportController : Controller
{
    private readonly ISupportTokenService _tokenService;
    private readonly SupportAccessOptions _options;
    private readonly ShellSettings _shellSettings;
    private readonly ILogger<SupportController> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="SupportController"/> class.
    /// </summary>
    public SupportController(
        ISupportTokenService tokenService,
        IOptions<SupportAccessOptions> options,
        ShellSettings shellSettings,
        ILogger<SupportController> logger)
    {
        _tokenService = tokenService;
        _options = options.Value;
        _shellSettings = shellSettings;
        _logger = logger;
    }

    /// <summary>
    /// Redeems a support token and signs in a read-only administrator session.
    /// </summary>
    [HttpGet]
    [Route("support/enter")]
    public async Task<IActionResult> Enter(string token, string? returnUrl = null)
    {
        var payload = _tokenService.Validate(token, _shellSettings.Name);

        if (payload is null)
        {
            _logger.LogWarning("Rejected a support token for tenant {Tenant}.", _shellSettings.Name);

            return StatusCode(StatusCodes.Status403Forbidden, "Invalid or expired support token.");
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, "platform-support"),
            new(ClaimTypes.Name, payload.PlatformUserId),

            // Administrator carries SiteOwner, so the admin UI renders. Writes are refused by
            // DemoLockdownMiddleware regardless of what this principal is allowed to do.
            new(ClaimTypes.Role, "Administrator"),

            new(SupportClaimTypes.PlatformAdmin, "true"),
            new(SupportClaimTypes.PlatformUserId, payload.PlatformUserId),
            new(SupportClaimTypes.Scope, payload.Scope),
            new(SupportClaimTypes.Reason, payload.Reason),
        };

        var identity = new ClaimsIdentity(
            claims,
            IdentityConstants.ApplicationScheme,
            ClaimTypes.Name,
            ClaimTypes.Role);

        await HttpContext.SignInAsync(
            IdentityConstants.ApplicationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties
            {
                IsPersistent = false,
                ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(_options.SessionMinutes),
                AllowRefresh = false,
            });

        _logger.LogInformation(
            "Support session opened on {Tenant} by {PlatformUser}, scope {Scope}. Reason: {Reason}.",
            _shellSettings.Name,
            payload.PlatformUserId,
            payload.Scope,
            payload.Reason);

        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl : "~/admin");
    }

    /// <summary>
    /// Ends a support session.
    /// </summary>
    [HttpGet]
    [Route("support/exit")]
    public async Task<IActionResult> Exit()
    {
        await HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);

        _logger.LogInformation("Support session closed on {Tenant}.", _shellSettings.Name);

        return LocalRedirect("~/");
    }
}
