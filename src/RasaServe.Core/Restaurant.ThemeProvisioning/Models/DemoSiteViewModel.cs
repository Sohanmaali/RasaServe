using System.Collections.Generic;

namespace Restaurant.ThemeProvisioning.Models;

/// <summary>
/// One tenant row on the Demo sites screen.
/// </summary>
public sealed class DemoSiteViewModel
{
    /// <summary>The tenant name.</summary>
    public required string Name { get; init; }

    /// <summary>Its shell state: Running, Uninitialized, Disabled …</summary>
    public required string State { get; init; }

    /// <summary>The public URL of the site.</summary>
    public required string Url { get; init; }

    /// <summary>The setup recipe it was provisioned from.</summary>
    public string? RecipeName { get; init; }

    /// <summary>Whether the tenant is locked down as a demo.</summary>
    public bool IsDemo { get; init; }
}

/// <summary>
/// The Demo sites screen.
/// </summary>
public sealed class DemoSiteIndexViewModel
{
    /// <summary>The tenants, marketing tenant excluded.</summary>
    public required IReadOnlyList<DemoSiteViewModel> Sites { get; init; }

    /// <summary>A message to show after a failed attempt to open a session.</summary>
    public string? Error { get; init; }

    /// <summary>Whether a support signing key is configured at all.</summary>
    public bool SupportConfigured { get; init; }
}
