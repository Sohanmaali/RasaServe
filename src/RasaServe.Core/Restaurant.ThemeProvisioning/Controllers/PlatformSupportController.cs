using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using OrchardCore.Admin;
using OrchardCore.Environment.Shell;

using Restaurant.ThemeProvisioning.Configuration;
using Restaurant.ThemeProvisioning.Models;
using Restaurant.ThemeProvisioning.Services;

namespace Restaurant.ThemeProvisioning.Controllers;

/// <summary>
/// The marketing (Default) tenant side: lists the demo sites and opens support sessions into them.
/// </summary>
[Admin]
public sealed class PlatformSupportController : Controller
{
    private readonly ISupportTokenService _tokenService;
    private readonly IShellHost _shellHost;
    private readonly ShellSettings _shellSettings;
    private readonly SupportAccessOptions _supportOptions;
    private readonly ILogger<PlatformSupportController> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="PlatformSupportController"/> class.
    /// </summary>
    public PlatformSupportController(
        ISupportTokenService tokenService,
        IShellHost shellHost,
        ShellSettings shellSettings,
        IOptions<SupportAccessOptions> supportOptions,
        ILogger<PlatformSupportController> logger)
    {
        _tokenService = tokenService;
        _shellHost = shellHost;
        _shellSettings = shellSettings;
        _supportOptions = supportOptions.Value;
        _logger = logger;
    }

    /// <summary>
    /// Lists every tenant other than the marketing site, with a button to open a session.
    /// </summary>
    [HttpGet]
    [Route("Admin/DemoSites")]
    public IActionResult Index(string? error = null)
    {
        if (!_shellSettings.IsDefaultShell())
        {
            return NotFound();
        }

        if (!User.IsInRole("Administrator"))
        {
            return Forbid();
        }

        var sites = _shellHost.GetAllSettings()
            .Where(settings => !settings.IsDefaultShell())
            .OrderBy(settings => settings.Name, StringComparer.OrdinalIgnoreCase)
            .Select(settings => new DemoSiteViewModel
            {
                Name = settings.Name,
                State = settings.State.ToString(),
                Url = BuildSiteUrl(settings),
                RecipeName = settings["RecipeName"],
                IsDemo = string.Equals(settings["DemoMode"], "true", StringComparison.OrdinalIgnoreCase),
            })
            .ToList();

        return View(new DemoSiteIndexViewModel
        {
            Sites = sites,
            Error = error,
            SupportConfigured = !string.IsNullOrWhiteSpace(_supportOptions.SigningKey),
        });
    }

    /// <summary>
    /// Mints a token and redirects straight into the tenant's support session — nothing to copy.
    /// </summary>
    [HttpPost]
    [Route("Admin/DemoSites/Enter")]
    [ValidateAntiForgeryToken]
    public IActionResult Enter(string tenant, string reason, string scope = SupportScopes.Read)
    {
        if (!_shellSettings.IsDefaultShell())
        {
            return NotFound();
        }

        if (!User.IsInRole("Administrator"))
        {
            return Forbid();
        }

        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 10)
        {
            return RedirectToAction(nameof(Index), new { error = "A reason of at least 10 characters is required." });
        }

        var target = _shellHost.GetAllSettings()
            .FirstOrDefault(settings => string.Equals(settings.Name, tenant, StringComparison.OrdinalIgnoreCase));

        if (target is null)
        {
            return RedirectToAction(nameof(Index), new { error = $"No tenant named '{tenant}'." });
        }

        var isDemo = string.Equals(target["DemoMode"], "true", StringComparison.OrdinalIgnoreCase);

        var requestedScope = string.Equals(scope, SupportScopes.Write, StringComparison.OrdinalIgnoreCase)
            ? SupportScopes.Write
            : SupportScopes.Read;

        // A write session is for demo upkeep. Customer tenants stay read-only until the second
        // approver flow from spec §120.4 exists.
        if (requestedScope == SupportScopes.Write && !isDemo)
        {
            return RedirectToAction(nameof(Index), new { error = "A write session may only be opened on a demo tenant." });
        }

        string url;

        try
        {
            url = BuildSupportUrl(target, reason.Trim(), requestedScope);
        }
        catch (InvalidOperationException exception)
        {
            _logger.LogError(exception, "Could not mint a support token for {Tenant}.", target.Name);

            return RedirectToAction(nameof(Index), new { error = exception.Message });
        }

        _logger.LogInformation(
            "{User} opened a {Scope} support session on {Tenant}. Reason: {Reason}",
            User.Identity?.Name,
            requestedScope,
            target.Name,
            reason.Trim());

        return Redirect(url);
    }

    /// <summary>
    /// Returns a single-use support link as JSON, for scripting or for pasting elsewhere.
    /// </summary>
    [HttpGet]
    [Route("Admin/PlatformSupport/Link")]
    public IActionResult Link(string tenant, string reason, string scope = SupportScopes.Read)
    {
        if (!_shellSettings.IsDefaultShell())
        {
            return NotFound();
        }

        if (!User.IsInRole("Administrator"))
        {
            return Forbid();
        }

        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 10)
        {
            return BadRequest("A reason of at least 10 characters is required.");
        }

        var target = _shellHost.GetAllSettings()
            .FirstOrDefault(settings => string.Equals(settings.Name, tenant, StringComparison.OrdinalIgnoreCase));

        if (target is null)
        {
            return NotFound($"No tenant named '{tenant}'.");
        }

        var requestedScope = string.Equals(scope, SupportScopes.Write, StringComparison.OrdinalIgnoreCase)
            ? SupportScopes.Write
            : SupportScopes.Read;

        if (requestedScope == SupportScopes.Write &&
            !string.Equals(target["DemoMode"], "true", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest("A write session may only be opened on a demo tenant.");
        }

        return Ok(new
        {
            tenant = target.Name,
            scope = requestedScope,
            url = BuildSupportUrl(target, reason.Trim(), requestedScope),
        });
    }

    private string BuildSupportUrl(ShellSettings target, string reason, string scope)
    {
        var token = _tokenService.CreateToken(target.Name, User.Identity?.Name ?? "unknown", reason, scope);

        return $"{BuildSiteUrl(target)}/support/enter?token={Uri.EscapeDataString(token)}";
    }

    private string BuildSiteUrl(ShellSettings target)
    {
        var host = string.IsNullOrEmpty(target.RequestUrlHost)
            ? Request.Host.Value
            : target.RequestUrlHost.Split(',', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? Request.Host.Value;

        var prefix = string.IsNullOrEmpty(target.RequestUrlPrefix)
            ? string.Empty
            : "/" + target.RequestUrlPrefix.Trim('/');

        return $"{Request.Scheme}://{host}{prefix}";
    }
}
