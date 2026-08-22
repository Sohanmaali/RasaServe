namespace Restaurant.ThemeProvisioning.Services;

/// <summary>
/// Claims that mark a session as a platform support session rather than a tenant login.
/// </summary>
public static class SupportClaimTypes
{
    /// <summary>
    /// Present, with value <c>true</c>, when the visitor entered through a signed support token
    /// minted by the marketing (Default) tenant.
    /// </summary>
    public const string PlatformAdmin = "rasaserve:platform-admin";

    /// <summary>
    /// The platform user who opened the session. Written to the audit trail.
    /// </summary>
    public const string PlatformUserId = "rasaserve:platform-user";

    /// <summary>
    /// The session scope: <c>read</c> or <c>write</c>. Only <c>write</c> may change anything.
    /// </summary>
    public const string Scope = "rasaserve:support-scope";

    /// <summary>
    /// The reason typed when the session was opened.
    /// </summary>
    public const string Reason = "rasaserve:support-reason";
}

/// <summary>
/// The two support session scopes.
/// </summary>
public static class SupportScopes
{
    /// <summary>Read the admin panel; every write is refused. The default.</summary>
    public const string Read = "read";

    /// <summary>Read and write. For demo tenants you maintain, not customer tenants.</summary>
    public const string Write = "write";
}
