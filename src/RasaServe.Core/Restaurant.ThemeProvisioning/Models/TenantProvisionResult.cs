namespace Restaurant.ThemeProvisioning.Models;

/// <summary>
/// What a provisioning attempt did.
/// </summary>
public enum ProvisioningOutcome
{
    /// <summary>The shell was created and set up.</summary>
    Created,

    /// <summary>A half-built shell was found and its setup was finished.</summary>
    Resumed,

    /// <summary>The tenant already runs. Nothing was done.</summary>
    AlreadyRunning,

    /// <summary>Another provisioning pass is mid-flight. Nothing was done.</summary>
    InProgress,

    /// <summary>An operator disabled this tenant, so provisioning refused to touch it.</summary>
    Refused,

    /// <summary>Setup ran and failed. See <see cref="TenantProvisionResult.Error"/>.</summary>
    Failed,
}

/// <summary>
/// The result of a provisioning attempt.
/// </summary>
public sealed class TenantProvisionResult
{
    /// <summary>The tenant slug the attempt targeted.</summary>
    public required string Slug { get; init; }

    /// <summary>What happened.</summary>
    public required ProvisioningOutcome Outcome { get; init; }

    /// <summary>The failure detail, when <see cref="Outcome"/> is <see cref="ProvisioningOutcome.Failed"/>.</summary>
    public string? Error { get; init; }

    /// <summary>Whether the tenant is usable after this attempt.</summary>
    public bool Succeeded
        => Outcome is ProvisioningOutcome.Created
            or ProvisioningOutcome.Resumed
            or ProvisioningOutcome.AlreadyRunning;
}
