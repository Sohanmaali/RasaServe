using System;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc;

using OrchardCore.Admin;
using OrchardCore.Environment.Shell;

using Restaurant.ThemeProvisioning.Services;

namespace Restaurant.ThemeProvisioning.Controllers;

/// <summary>
/// The marketing (Default) tenant side: mints a support entry link for a demo tenant.
/// </summary>
[Admin]
public sealed class PlatformSupportController : Controller
{
    private readonly ISupportTokenService _tokenService;
    private readonly IShellHost _shellHost;
    private readonly ShellSettings _shellSettings;

    /// <summary>
    /// Initializes a new instance of the <see cref="PlatformSupportController"/> class.
    /// </summary>
    public PlatformSupportController(
        ISupportTokenService tokenService,
        IShellHost shellHost,
        ShellSettings shellSettings)
    {
        _tokenService = tokenService;
        _shellHost = shellHost;
        _shellSettings = shellSettings;
    }

    /// <summary>
    /// Returns a single-use support link for the given tenant. Only the platform administrator on
    /// the Default tenant may mint one.
    /// </summary>
    [HttpGet]
    [Route("Admin/PlatformSupport/Link")]
    public Task<IActionResult> Link(string tenant, string reason, string scope = SupportScopes.Read)
    {
        if (!_shellSettings.IsDefaultShell())
        {
            return Task.FromResult<IActionResult>(NotFound());
        }

        if (!User.IsInRole("Administrator"))
        {
            return Task.FromResult<IActionResult>(Forbid());
        }

        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 10)
        {
            return Task.FromResult<IActionResult>(
                BadRequest("A reason of at least 10 characters is required."));
        }

        var target = _shellHost.GetAllSettings()
            .FirstOrDefault(settings => string.Equals(settings.Name, tenant, StringComparison.OrdinalIgnoreCase));

        if (target is null)
        {
            return Task.FromResult<IActionResult>(NotFound($"No tenant named '{tenant}'."));
        }

        var requestedScope = string.Equals(scope, SupportScopes.Write, StringComparison.OrdinalIgnoreCase)
            ? SupportScopes.Write
            : SupportScopes.Read;

        // A write session is for demo upkeep. Customer tenants stay read-only until the second
        // approver flow from spec §120.4 exists.
        if (requestedScope == SupportScopes.Write &&
            !string.Equals(target["DemoMode"], "true", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult<IActionResult>(
                BadRequest("A write session may only be opened on a demo tenant."));
        }

        var token = _tokenService.CreateToken(target.Name, User.Identity?.Name ?? "unknown", reason.Trim(), requestedScope);

        var prefix = string.IsNullOrEmpty(target.RequestUrlPrefix)
            ? string.Empty
            : "/" + target.RequestUrlPrefix.Trim('/');

        return Task.FromResult<IActionResult>(Ok(new
        {
            tenant = target.Name,
            scope = requestedScope,
            url = $"{Request.Scheme}://{Request.Host}{prefix}/support/enter?token={Uri.EscapeDataString(token)}",
        }));
    }
}
