using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using OrchardCore.Environment.Shell;
using OrchardCore.Environment.Shell.Models;
using OrchardCore.Recipes.Models;
using OrchardCore.Setup.Services;

using Restaurant.ThemeProvisioning.Configuration;
using Restaurant.ThemeProvisioning.Models;

namespace Restaurant.ThemeProvisioning.Services;

/// <summary>
/// Creates tenants from code: the only place in RasaServe that builds a shell.
/// </summary>
public interface ITenantProvisioner
{
    /// <summary>
    /// Creates the tenant and runs its setup recipe. Safe to call twice: an existing running
    /// tenant is left alone, and a half-built one is finished rather than duplicated.
    /// </summary>
    Task<TenantProvisionResult> ProvisionAsync(TenantProvisionRequest request, CancellationToken cancellationToken = default);
}

/// <inheritdoc/>
public sealed class TenantProvisioner : ITenantProvisioner
{
    private readonly IShellHost _shellHost;
    private readonly IShellSettingsManager _shellSettingsManager;
    private readonly ShellSettings _currentShellSettings;
    private readonly ISlugPolicy _slugPolicy;
    private readonly ProvisioningOptions _options;
    private readonly ILogger<TenantProvisioner> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="TenantProvisioner"/> class.
    /// </summary>
    public TenantProvisioner(
        IShellHost shellHost,
        IShellSettingsManager shellSettingsManager,
        ShellSettings currentShellSettings,
        ISlugPolicy slugPolicy,
        IOptions<ProvisioningOptions> options,
        ILogger<TenantProvisioner> logger)
    {
        _shellHost = shellHost;
        _shellSettingsManager = shellSettingsManager;
        _currentShellSettings = currentShellSettings;
        _slugPolicy = slugPolicy;
        _options = options.Value;
        _logger = logger;
    }

    /// <inheritdoc/>
    public async Task<TenantProvisionResult> ProvisionAsync(TenantProvisionRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!_slugPolicy.IsAllowed(request.Slug, out var reason))
        {
            return Failed(request.Slug, reason ?? "Invalid slug.");
        }

        var existing = _shellHost.GetAllSettings()
            .FirstOrDefault(settings => string.Equals(settings.Name, request.Slug, StringComparison.OrdinalIgnoreCase));

        // Idempotency: what we do depends entirely on the state a previous attempt left behind.
        if (existing is not null)
        {
            switch (existing.State)
            {
                case TenantState.Running:
                    return new TenantProvisionResult { Slug = request.Slug, Outcome = ProvisioningOutcome.AlreadyRunning };

                case TenantState.Initializing:
                    return new TenantProvisionResult { Slug = request.Slug, Outcome = ProvisioningOutcome.InProgress };

                case TenantState.Disabled:
                    _logger.LogInformation("Tenant {Slug} is disabled; provisioning refused to touch it.", request.Slug);

                    return new TenantProvisionResult { Slug = request.Slug, Outcome = ProvisioningOutcome.Refused };

                case TenantState.Uninitialized:
                default:
                    _logger.LogInformation("Tenant {Slug} was left uninitialized; resuming setup.", request.Slug);

                    break;
            }
        }

        var settings = existing ?? _shellSettingsManager.CreateDefaultSettings();

        settings.Name = request.Slug;
        settings.State = TenantState.Uninitialized;

        if (string.IsNullOrEmpty(_options.TenantHostPattern))
        {
            // Development: tenants live under a URL prefix on the same host.
            settings.RequestUrlPrefix = request.Slug;
            settings.RequestUrlHost = _currentShellSettings.RequestUrlHost;
        }
        else
        {
            settings.RequestUrlPrefix = null;
            settings.RequestUrlHost = _options.TenantHostPattern.Replace("{slug}", request.Slug, StringComparison.OrdinalIgnoreCase);
        }

        var connectionString = string.IsNullOrEmpty(_options.ConnectionString)
            ? _currentShellSettings["ConnectionString"]
            : _options.ConnectionString;

        var databaseProvider = string.IsNullOrEmpty(_options.DatabaseProvider)
            ? _currentShellSettings["DatabaseProvider"]
            : _options.DatabaseProvider;

        settings["ConnectionString"] = connectionString;
        settings["DatabaseProvider"] = databaseProvider;
        settings["Schema"] = request.Slug;
        settings["RecipeName"] = request.RecipeName;
        settings["Secret"] = Guid.NewGuid().ToString();

        if (request.DemoMode)
        {
            settings["DemoMode"] = "true";
        }

        await _shellHost.UpdateShellSettingsAsync(settings);

        cancellationToken.ThrowIfCancellationRequested();

        string? failure = null;

        // Setup must run inside the new tenant's own scope: its ISetupService, recipe harvesters
        // and data services are all shell-scoped.
        var scope = await _shellHost.GetScopeAsync(settings);

        await scope.UsingAsync(async shellScope =>
        {
            var setupService = shellScope.ServiceProvider.GetRequiredService<ISetupService>();

            var recipe = (await setupService.GetSetupRecipesAsync())
                .FirstOrDefault(descriptor => string.Equals(descriptor.Name, request.RecipeName, StringComparison.OrdinalIgnoreCase));

            if (recipe is null)
            {
                failure = $"Setup recipe '{request.RecipeName}' was not found.";

                return;
            }

            var context = new SetupContext
            {
                ShellSettings = settings,
                Recipe = recipe,
                Errors = new Dictionary<string, string>(),
                Properties = new Dictionary<string, object>
                {
                    [SetupKeys.SiteName] = request.SiteName,
                    [SetupKeys.AdminUsername] = request.AdminUsername,
                    [SetupKeys.AdminEmail] = request.AdminEmail,
                    [SetupKeys.AdminPassword] = request.AdminPassword,
                    [SetupKeys.SiteTimeZone] = request.TimeZoneId,
                    [SetupKeys.DatabaseProvider] = databaseProvider,
                    [SetupKeys.DatabaseConnectionString] = connectionString,
                    [SetupKeys.DatabaseTablePrefix] = string.Empty,
                    [SetupKeys.DatabaseSchema] = request.Slug,
                },
            };

            await setupService.SetupAsync(context);

            if (context.Errors.Count > 0)
            {
                failure = string.Join("; ", context.Errors.Select(error => $"{error.Key}: {error.Value}"));
            }
        });

        if (failure is not null)
        {
            _logger.LogError("Provisioning {Slug} failed: {Error}", request.Slug, failure);

            return Failed(request.Slug, failure);
        }

        _logger.LogInformation("Provisioned tenant {Slug} from recipe {Recipe}.", request.Slug, request.RecipeName);

        return new TenantProvisionResult
        {
            Slug = request.Slug,
            Outcome = existing is null ? ProvisioningOutcome.Created : ProvisioningOutcome.Resumed,
        };
    }

    private static TenantProvisionResult Failed(string slug, string error)
        => new() { Slug = slug, Outcome = ProvisioningOutcome.Failed, Error = error };
}
