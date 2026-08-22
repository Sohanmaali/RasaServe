using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Restaurant.ThemeProvisioning.Services;

/// <summary>
/// Turns a name into a tenant slug and refuses the ones that must never become a tenant.
/// </summary>
public interface ISlugPolicy
{
    /// <summary>Converts arbitrary text into a candidate slug.</summary>
    string Slugify(string value);

    /// <summary>Whether a slug is well formed and not reserved.</summary>
    bool IsAllowed(string slug, out string? reason);
}

/// <inheritdoc/>
public sealed class SlugPolicy : ISlugPolicy
{
    // Subdomains that must never be handed out: they collide with platform surfaces, mail, or
    // certificate validation. A retired slug is never reissued either (see spec §118.4).
    private static readonly HashSet<string> _reserved = new(StringComparer.OrdinalIgnoreCase)
    {
        "www", "admin", "api", "app", "mail", "smtp", "imap", "pop", "ftp", "ns", "ns1", "ns2",
        "status", "support", "help", "billing", "account", "accounts", "login", "signup", "signin",
        "static", "assets", "cdn", "media", "img", "images", "blog", "docs", "dev", "test",
        "staging", "demo", "default", "host", "platform", "rasaserve", "autodiscover",
    };

    private const int MinLength = 3;
    private const int MaxLength = 40;

    /// <inheritdoc/>
    public string Slugify(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(value.Length);

        foreach (var character in value.Trim().ToLowerInvariant())
        {
            if (char.IsAsciiLetterOrDigit(character))
            {
                builder.Append(character);
            }
            else if (builder.Length > 0 && builder[^1] != '-')
            {
                builder.Append('-');
            }
        }

        return builder.ToString().Trim('-');
    }

    /// <inheritdoc/>
    public bool IsAllowed(string slug, out string? reason)
    {
        if (string.IsNullOrWhiteSpace(slug) || slug.Length < MinLength || slug.Length > MaxLength)
        {
            reason = $"A slug must be between {MinLength} and {MaxLength} characters.";

            return false;
        }

        if (!slug.All(character => char.IsAsciiLetterOrDigit(character) || character == '-'))
        {
            reason = "A slug may only contain letters, digits and hyphens.";

            return false;
        }

        if (slug[0] == '-' || slug[^1] == '-')
        {
            reason = "A slug may not start or end with a hyphen.";

            return false;
        }

        if (_reserved.Contains(slug))
        {
            reason = $"'{slug}' is reserved.";

            return false;
        }

        reason = null;

        return true;
    }
}
