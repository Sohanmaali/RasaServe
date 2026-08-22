using System;
using System.Threading.Tasks;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using OrchardCore.Environment.Shell;
using OrchardCore.Environment.Shell.Scope;
using OrchardCore.Modules;
using OrchardCore.Setup.Events;
using OrchardCore.Setup.Services;

using Restaurant.ThemeProvisioning.Configuration;

namespace Restaurant.ThemeProvisioning.Services;

/// <summary>
/// Tracks whether this shell has already run the demo seeder, so activation does not repeat the
/// work on every reload. Registered as a singleton, therefore one instance per tenant.
/// </summary>
public sealed class DemoSeedingState
{
    private int _seeded;

    /// <summary>
    /// Returns true exactly once per shell lifetime.
    /// </summary>
    public bool TryClaim() => System.Threading.Interlocked.Exchange(ref _seeded, 1) == 0;
}

/// <summary>
/// Seeds the demo tenants as soon as the marketing site finishes its own setup.
/// </summary>
public sealed class DemoSeedingSetupEventHandler : ISetupEventHandler
{
    private readonly ShellSettings _shellSettings;

    /// <summary>
    /// Initializes a new instance of the <see cref="DemoSeedingSetupEventHandler"/> class.
    /// </summary>
    public DemoSeedingSetupEventHandler(ShellSettings shellSettings)
    {
        _shellSettings = shellSettings;
    }

    /// <inheritdoc/>
    public Task SetupAsync(SetupContext context) => Task.CompletedTask;

    /// <inheritdoc/>
    public Task FailedAsync(SetupContext context) => Task.CompletedTask;

    /// <inheritdoc/>
    public Task SucceededAsync()
    {
        // This module is enabled on demo and restaurant tenants too, and their setup raises this
        // event as well. Bail before the deferred task resolves anything: the seeder's dependencies
        // only exist on the marketing shell.
        if (!_shellSettings.IsDefaultShell())
        {
            return Task.CompletedTask;
        }

        // Deferred: setup is still running here, and provisioning needs the finished shell.
        ShellScope.AddDeferredTask(async scope =>
        {
            var state = scope.ServiceProvider.GetRequiredService<DemoSeedingState>();

            if (!state.TryClaim())
            {
                return;
            }

            var seeder = scope.ServiceProvider.GetRequiredService<IDemoTenantSeeder>();

            await seeder.SeedAsync();
        });

        return Task.CompletedTask;
    }
}

/// <summary>
/// Catches the case the setup event cannot: a marketing site that was already set up before this
/// module existed, or a theme added after the site was built. Seeding is idempotent, so the worst
/// case on activation is a handful of cheap shell-state checks.
/// </summary>
public sealed class DemoSeedingTenantEvents : ModularTenantEvents
{
    private readonly ShellSettings _shellSettings;
    private readonly ProvisioningOptions _options;
    private readonly ILogger<DemoSeedingTenantEvents> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="DemoSeedingTenantEvents"/> class.
    /// </summary>
    public DemoSeedingTenantEvents(
        ShellSettings shellSettings,
        IOptions<ProvisioningOptions> options,
        ILogger<DemoSeedingTenantEvents> logger)
    {
        _shellSettings = shellSettings;
        _options = options.Value;
        _logger = logger;
    }

    /// <inheritdoc/>
    public override Task ActivatedAsync()
    {
        if (!_options.SeedDemoTenants || !_options.SeedOnActivation || !_shellSettings.IsDefaultShell())
        {
            return Task.CompletedTask;
        }

        ShellScope.AddDeferredTask(async scope =>
        {
            var state = scope.ServiceProvider.GetRequiredService<DemoSeedingState>();

            if (!state.TryClaim())
            {
                return;
            }

            try
            {
                var seeder = scope.ServiceProvider.GetRequiredService<IDemoTenantSeeder>();

                await seeder.SeedAsync();
            }
            catch (Exception exception)
            {
                // Never take the marketing site down because a demo could not be built.
                _logger.LogError(exception, "Demo tenant seeding failed on activation.");
            }
        });

        return Task.CompletedTask;
    }
}
