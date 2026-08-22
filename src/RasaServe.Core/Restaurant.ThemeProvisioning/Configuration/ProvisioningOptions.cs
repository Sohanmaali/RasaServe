using System;
using System.Collections.Generic;

namespace Restaurant.ThemeProvisioning.Configuration;

/// <summary>
/// Options for tenant provisioning and demo seeding, bound from <c>RasaServe:Provisioning</c>.
/// </summary>
public sealed class ProvisioningOptions
{
    /// <summary>
    /// The configuration section this class is bound from.
    /// </summary>
    public const string SectionName = "RasaServe:Provisioning";

    /// <summary>
    /// Whether a demo tenant is seeded for every shipped theme once the marketing site is set up.
    /// </summary>
    public bool SeedDemoTenants { get; set; } = true;

    /// <summary>
    /// Also re-checks the demo tenants on every activation of the marketing site, which covers a
    /// site that was set up before this module existed.
    /// </summary>
    public bool SeedOnActivation { get; set; } = true;

    /// <summary>
    /// Connection string for provisioned tenants. Empty means "reuse the marketing tenant's own
    /// connection string", which is what you want in development.
    /// </summary>
    public string ConnectionString { get; set; } = string.Empty;

    /// <summary>
    /// Database provider for provisioned tenants. Empty means "reuse the marketing tenant's".
    /// </summary>
    public string DatabaseProvider { get; set; } = string.Empty;

    /// <summary>
    /// Host pattern for provisioned tenants, for example <c>{slug}.rasaserve.com</c>. Empty means
    /// tenants are addressed by URL prefix (<c>/saffron</c>) instead, as in development.
    /// </summary>
    public string TenantHostPattern { get; set; } = string.Empty;

    /// <summary>
    /// Admin account created inside each demo tenant. Its password is generated and thrown away —
    /// a demo is entered through a support session, not a login.
    /// </summary>
    public string DemoAdminUsername { get; set; } = "demo-admin";

    /// <summary>
    /// Email for the demo admin account.
    /// </summary>
    public string DemoAdminEmail { get; set; } = "demo@rasaserve.net";

    /// <summary>
    /// Time zone applied to demo tenants.
    /// </summary>
    public string DemoTimeZoneId { get; set; } = "Asia/Kolkata";

    /// <summary>
    /// Recipes that must never get a demo tenant — the marketing site's own recipe, above all.
    /// </summary>
    public List<string> ExcludedRecipes { get; set; } = ["RasaServe Marketing Theme", "Blank", "Headless"];

    /// <summary>
    /// Only setup recipes carrying one of these tags are treated as themes worth demoing. Empty
    /// means every setup recipe that is not excluded.
    /// </summary>
    public List<string> DemoRecipeTags { get; set; } = ["RasaServe"];

    /// <summary>
    /// Explicit demo tenants. When empty, the seeder discovers them from the shipped setup recipes,
    /// so a new theme gets a demo without touching configuration.
    /// </summary>
    public List<DemoTenantOptions> DemoTenants { get; set; } = [];
}

/// <summary>
/// One explicitly configured demo tenant.
/// </summary>
public sealed class DemoTenantOptions
{
    /// <summary>The tenant slug, which is also its URL prefix or subdomain.</summary>
    public string Slug { get; set; } = string.Empty;

    /// <summary>The site name shown inside the demo.</summary>
    public string SiteName { get; set; } = string.Empty;

    /// <summary>The setup recipe to run, matched on the recipe's <c>name</c>.</summary>
    public string RecipeName { get; set; } = string.Empty;
}
