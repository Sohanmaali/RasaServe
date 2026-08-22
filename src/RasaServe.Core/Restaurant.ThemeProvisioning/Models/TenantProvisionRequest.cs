namespace Restaurant.ThemeProvisioning.Models;

/// <summary>
/// Everything needed to create one tenant and run its setup recipe.
/// </summary>
public sealed class TenantProvisionRequest
{
    /// <summary>The tenant slug: shell name, schema, and URL prefix or subdomain.</summary>
    public required string Slug { get; init; }

    /// <summary>The site name shown inside the tenant.</summary>
    public required string SiteName { get; init; }

    /// <summary>The setup recipe to run, matched on the recipe's <c>name</c> field.</summary>
    public required string RecipeName { get; init; }

    /// <summary>Admin username created by setup.</summary>
    public required string AdminUsername { get; init; }

    /// <summary>Admin email created by setup.</summary>
    public required string AdminEmail { get; init; }

    /// <summary>Admin password created by setup.</summary>
    public required string AdminPassword { get; init; }

    /// <summary>Time zone for the new site.</summary>
    public string TimeZoneId { get; init; } = "Asia/Kolkata";

    /// <summary>
    /// Marks the tenant as a demo, which seals its admin panel and blocks writes.
    /// See <see cref="Middleware.DemoLockdownMiddleware"/>.
    /// </summary>
    public bool DemoMode { get; init; }
}
