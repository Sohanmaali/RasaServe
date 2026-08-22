using System;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

using Restaurant.ThemeProvisioning.Configuration;

namespace Restaurant.ThemeProvisioning.Services;

/// <summary>
/// The payload carried by a support entry token.
/// </summary>
public sealed class SupportTokenPayload
{
    /// <summary>The tenant the token is bound to. A token for one tenant is useless on another.</summary>
    [JsonPropertyName("t")]
    public string Tenant { get; set; } = string.Empty;

    /// <summary>The platform user who minted it.</summary>
    [JsonPropertyName("u")]
    public string PlatformUserId { get; set; } = string.Empty;

    /// <summary>The typed reason.</summary>
    [JsonPropertyName("r")]
    public string Reason { get; set; } = string.Empty;

    /// <summary>Expiry, as Unix seconds.</summary>
    [JsonPropertyName("e")]
    public long ExpiresAt { get; set; }

    /// <summary>Session scope: <c>read</c> or <c>write</c>.</summary>
    [JsonPropertyName("s")]
    public string Scope { get; set; } = SupportScopes.Read;

    /// <summary>Nonce, so a token can only be redeemed once.</summary>
    [JsonPropertyName("n")]
    public string Nonce { get; set; } = string.Empty;
}

/// <summary>
/// Mints and validates the short-lived signed tokens that let a platform administrator open a
/// read-only support session inside another tenant.
/// </summary>
public interface ISupportTokenService
{
    /// <summary>
    /// Mints a token for the given tenant. Called on the marketing (Default) tenant.
    /// </summary>
    string CreateToken(string tenant, string platformUserId, string reason, string scope = SupportScopes.Read);

    /// <summary>
    /// Validates a token against the current tenant and burns its nonce. Returns null when the
    /// token is missing, malformed, expired, for another tenant, or already redeemed.
    /// </summary>
    SupportTokenPayload? Validate(string token, string currentTenant);
}

/// <inheritdoc/>
public sealed class SupportTokenService : ISupportTokenService
{
    private const string NoncePrefix = "rasaserve:support-nonce:";

    private readonly SupportAccessOptions _options;
    private readonly IMemoryCache _cache;

    /// <summary>
    /// Initializes a new instance of the <see cref="SupportTokenService"/> class.
    /// </summary>
    public SupportTokenService(IOptions<SupportAccessOptions> options, IMemoryCache cache)
    {
        _options = options.Value;
        _cache = cache;
    }

    /// <inheritdoc/>
    public string CreateToken(string tenant, string platformUserId, string reason, string scope = SupportScopes.Read)
    {
        if (string.IsNullOrWhiteSpace(_options.SigningKey))
        {
            throw new InvalidOperationException(
                $"No support signing key configured. Set {SupportAccessOptions.SectionName}:SigningKey.");
        }

        var payload = new SupportTokenPayload
        {
            Tenant = tenant,
            PlatformUserId = platformUserId,
            Reason = reason,
            Scope = string.Equals(scope, SupportScopes.Write, StringComparison.OrdinalIgnoreCase) ? SupportScopes.Write : SupportScopes.Read,
            ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(_options.TokenLifetimeMinutes).ToUnixTimeSeconds(),
            Nonce = Convert.ToHexString(RandomNumberGenerator.GetBytes(16)),
        };

        var body = Base64UrlEncode(JsonSerializer.SerializeToUtf8Bytes(payload));

        return body + "." + Base64UrlEncode(Sign(body));
    }

    /// <inheritdoc/>
    public SupportTokenPayload? Validate(string token, string currentTenant)
    {
        if (string.IsNullOrWhiteSpace(_options.SigningKey) || string.IsNullOrWhiteSpace(token))
        {
            return null;
        }

        var separator = token.IndexOf('.', StringComparison.Ordinal);

        if (separator <= 0 || separator == token.Length - 1)
        {
            return null;
        }

        var body = token[..separator];

        byte[] presented;

        try
        {
            presented = Base64UrlDecode(token[(separator + 1)..]);
        }
        catch (FormatException)
        {
            return null;
        }

        // Constant-time: a timing oracle here would leak the signing key one byte at a time.
        if (!CryptographicOperations.FixedTimeEquals(presented, Sign(body)))
        {
            return null;
        }

        SupportTokenPayload? payload;

        try
        {
            payload = JsonSerializer.Deserialize<SupportTokenPayload>(Base64UrlDecode(body));
        }
        catch (Exception exception) when (exception is FormatException or JsonException)
        {
            return null;
        }

        if (payload is null ||
            !string.Equals(payload.Tenant, currentTenant, StringComparison.OrdinalIgnoreCase) ||
            payload.ExpiresAt < DateTimeOffset.UtcNow.ToUnixTimeSeconds())
        {
            return null;
        }

        // Single use. The nonce is held only as long as the token could still be replayed.
        var nonceKey = NoncePrefix + payload.Nonce;

        if (_cache.TryGetValue(nonceKey, out _))
        {
            return null;
        }

        _cache.Set(nonceKey, true, DateTimeOffset.FromUnixTimeSeconds(payload.ExpiresAt));

        return payload;
    }

    private byte[] Sign(string body)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(_options.SigningKey));

        return hmac.ComputeHash(Encoding.UTF8.GetBytes(body));
    }

    private static string Base64UrlEncode(byte[] value)
        => Convert.ToBase64String(value).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[] Base64UrlDecode(string value)
    {
        var padded = value.Replace('-', '+').Replace('_', '/');

        return Convert.FromBase64String(padded.PadRight(padded.Length + ((4 - (padded.Length % 4)) % 4), '='));
    }
}
