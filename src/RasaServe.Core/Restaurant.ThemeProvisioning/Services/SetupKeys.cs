namespace Restaurant.ThemeProvisioning.Services;

/// <summary>
/// Keys read out of <c>SetupContext.Properties</c> by Orchard's setup pipeline.
/// </summary>
/// <remarks>
/// Orchard's own <c>SetupConstants</c> is not public in 3.0.1, so the names are mirrored here.
/// They are a contract with the setup service: if a provisioned tenant ever comes up with an empty
/// site name or no admin account, check these against the Orchard version first.
/// </remarks>
public static class SetupKeys
{
    /// <summary>The site name.</summary>
    public const string SiteName = "SiteName";

    /// <summary>The admin account's user name.</summary>
    public const string AdminUsername = "AdminUsername";

    /// <summary>The admin account's email.</summary>
    public const string AdminEmail = "AdminEmail";

    /// <summary>The admin account's password.</summary>
    public const string AdminPassword = "AdminPassword";

    /// <summary>The site time zone.</summary>
    public const string SiteTimeZone = "SiteTimeZone";

    /// <summary>The database provider name.</summary>
    public const string DatabaseProvider = "DatabaseProvider";

    /// <summary>The database connection string.</summary>
    public const string DatabaseConnectionString = "DatabaseConnectionString";

    /// <summary>The table prefix, when tenants share a schema.</summary>
    public const string DatabaseTablePrefix = "DatabaseTablePrefix";

    /// <summary>The schema, when each tenant gets its own.</summary>
    public const string DatabaseSchema = "DatabaseSchema";
}
