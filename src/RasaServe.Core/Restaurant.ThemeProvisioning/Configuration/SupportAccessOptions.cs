namespace Restaurant.ThemeProvisioning.Configuration;

/// <summary>
/// Options for demo lockdown and platform support sessions, bound from <c>RasaServe:Support</c>.
/// The signing key must be identical on the marketing (Default) tenant and on every demo tenant,
/// so keep it in host configuration rather than per-tenant settings.
/// </summary>
public sealed class SupportAccessOptions
{
    /// <summary>
    /// The configuration section this class is bound from.
    /// </summary>
    public const string SectionName = "RasaServe:Support";

    /// <summary>
    /// HMAC key used to sign support entry tokens. No key means no support access: minting and
    /// validation both fail closed.
    /// </summary>
    public string SigningKey { get; set; } = string.Empty;

    /// <summary>
    /// How long a minted token stays valid before it must be re-issued. Kept short on purpose.
    /// </summary>
    public int TokenLifetimeMinutes { get; set; } = 5;

    /// <summary>
    /// Maximum length of the support session created once a token is redeemed.
    /// </summary>
    public int SessionMinutes { get; set; } = 30;
}
