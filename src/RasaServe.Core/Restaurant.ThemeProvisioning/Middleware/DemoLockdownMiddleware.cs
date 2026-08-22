using System;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using OrchardCore.Admin;
using OrchardCore.Environment.Shell;

using Restaurant.ThemeProvisioning.Services;

namespace Restaurant.ThemeProvisioning.Middleware;

/// <summary>
/// Seals a demo tenant: the admin panel and every write return 403, except for a platform support
/// session opened with a signed token from the marketing tenant, which may read the admin panel.
/// </summary>
/// <remarks>
/// A tenant is a demo when its shell settings carry <c>DemoMode = true</c>. The check is by URL
/// prefix rather than <see cref="AdminAttribute"/> because this runs before MVC has selected an
/// endpoint, so the attribute has not been applied yet.
/// </remarks>
public sealed class DemoLockdownMiddleware
{
    // Sign-in surfaces are closed on a demo: there is no account anyone is meant to use.
    private static readonly string[] _blockedPaths =
    [
        "/Login",
        "/Register",
        "/ResetPassword",
        "/ForgotPassword",
        "/ChangePassword",
        "/ExternalLogin",
    ];

    private readonly RequestDelegate _next;
    private readonly AdminOptions _adminOptions;
    private readonly ILogger<DemoLockdownMiddleware> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="DemoLockdownMiddleware"/> class.
    /// </summary>
    public DemoLockdownMiddleware(
        RequestDelegate next,
        IOptions<AdminOptions> adminOptions,
        ILogger<DemoLockdownMiddleware> logger)
    {
        _next = next;
        _adminOptions = adminOptions.Value;
        _logger = logger;
    }

    /// <summary>
    /// Runs the lockdown check for the current request.
    /// </summary>
    public async Task InvokeAsync(HttpContext context, ShellSettings shellSettings)
    {
        if (!IsDemo(shellSettings))
        {
            await _next(context);

            return;
        }

        var path = context.Request.Path;

        // The support entry point must stay reachable, otherwise nobody can ever get in.
        if (path.StartsWithSegments("/support", StringComparison.OrdinalIgnoreCase))
        {
            await _next(context);

            return;
        }

        var isAdmin = IsAdminRequest(path);
        var isWrite = !HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method);

        if (!isAdmin && !isWrite && !IsBlockedPath(path))
        {
            await _next(context);

            return;
        }

        // This middleware runs ahead of UseAuthentication, so context.User is still anonymous.
        // Ask the cookie handler directly rather than depending on middleware ordering.
        var principal = context.User;

        if (principal?.Identity?.IsAuthenticated != true)
        {
            var authentication = await context.AuthenticateAsync(IdentityConstants.ApplicationScheme);

            if (authentication.Succeeded)
            {
                principal = authentication.Principal;
            }
        }

        var isPlatformAdmin = principal?.HasClaim(SupportClaimTypes.PlatformAdmin, "true") == true;

        var mayWrite = isPlatformAdmin
            && principal?.HasClaim(SupportClaimTypes.Scope, SupportScopes.Write) == true;

        // A read session views the admin panel; a write session also maintains the demo content.
        if (isPlatformAdmin && (!isWrite || mayWrite))
        {
            await _next(context);

            return;
        }

        _logger.LogInformation(
            "Demo lockdown refused {Method} {Path} on tenant {Tenant}.",
            context.Request.Method,
            path.Value,
            shellSettings.Name);

        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        context.Response.ContentType = "text/plain; charset=utf-8";

        await context.Response.WriteAsync(
            isPlatformAdmin
                ? "This is a demo site. This support session is read-only; mint one with scope=write to edit."
                : "This is a demo site. The admin panel is disabled.");
    }

    private static bool IsDemo(ShellSettings shellSettings)
        => string.Equals(shellSettings["DemoMode"], "true", StringComparison.OrdinalIgnoreCase);

    private static bool IsBlockedPath(PathString path)
    {
        foreach (var blocked in _blockedPaths)
        {
            if (path.StartsWithSegments(blocked, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private bool IsAdminRequest(PathString path)
    {
        var prefix = "/" + _adminOptions.AdminUrlPrefix.Trim('/');

        return path.StartsWithSegments(prefix, StringComparison.OrdinalIgnoreCase);
    }
}
