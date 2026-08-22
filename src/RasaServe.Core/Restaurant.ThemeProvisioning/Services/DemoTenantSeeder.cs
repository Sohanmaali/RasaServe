using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using OrchardCore.Environment.Shell;
using OrchardCore.Recipes.Models;
using OrchardCore.Recipes.Services;

using Restaurant.ThemeProvisioning.Configuration;
using Restaurant.ThemeProvisioning.Models;

namespace Restaurant.ThemeProvisioning.Services;

/// <summary>
/// Gives every shipped theme a live demo tenant.
/// </summary>
public interface IDemoTenantSeeder
{
    /// <summary>
    /// Provisions a demo tenant for each theme that does not have one yet. Idempotent: themes that
    /// already have a running demo are skipped, so it is safe to run on every start.
    /// </summary>
    Task<IReadOnlyList<TenantProvisionResult>> SeedAsync(CancellationToken cancellationToken = default);
}

/// <inheritdoc/>
public sealed class DemoTenantSeeder : IDemoTenantSeeder
{
    private readonly ITenantProvisioner _provisioner;
    private readonly IEnumerable<IRecipeHarvester> _recipeHarvesters;
    private readonly ISlugPolicy _slugPolicy;
    private readonly ShellSettings _shellSettings;
    private readonly ProvisioningOptions _options;
    private readonly ILogger<DemoTenantSeeder> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="DemoTenantSeeder"/> class.
    /// </summary>
    public DemoTenantSeeder(
        ITenantProvisioner provisioner,
        IEnumerable<IRecipeHarvester> recipeHarvesters,
        ISlugPolicy slugPolicy,
        ShellSettings shellSettings,
        IOptions<ProvisioningOptions> options,
        ILogger<DemoTenantSeeder> logger)
    {
        _provisioner = provisioner;
        _recipeHarvesters = recipeHarvesters;
        _slugPolicy = slugPolicy;
        _shellSettings = shellSettings;
        _options = options.Value;
        _logger = logger;
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<TenantProvisionResult>> SeedAsync(CancellationToken cancellationToken = default)
    {
        if (!_options.SeedDemoTenants)
        {
            return [];
        }

        // Only the marketing site seeds demos. A restaurant tenant creating tenants would be a bug.
        if (!_shellSettings.IsDefaultShell())
        {
            return [];
        }

        var demos = _options.DemoTenants.Count > 0
            ? _options.DemoTenants
            : await DiscoverAsync();

        if (demos.Count == 0)
        {
            _logger.LogInformation("No theme recipes qualified for a demo tenant.");

            return [];
        }

        var results = new List<TenantProvisionResult>(demos.Count);

        foreach (var demo in demos)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var request = new TenantProvisionRequest
            {
                Slug = demo.Slug,
                SiteName = demo.SiteName,
                RecipeName = demo.RecipeName,
                AdminUsername = _options.DemoAdminUsername,
                AdminEmail = _options.DemoAdminEmail,

                // Generated, used once, never stored: a demo is entered through a support
                // session, so no human needs this password.
                AdminPassword = GeneratePassword(),
                TimeZoneId = _options.DemoTimeZoneId,
                DemoMode = true,
            };

            try
            {
                var result = await _provisioner.ProvisionAsync(request, cancellationToken);

                results.Add(result);

                _logger.LogInformation("Demo tenant {Slug}: {Outcome}.", result.Slug, result.Outcome);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // One broken theme must not stop the rest of the catalogue from coming up.
                _logger.LogError(exception, "Seeding demo tenant {Slug} threw.", demo.Slug);

                results.Add(new TenantProvisionResult
                {
                    Slug = demo.Slug,
                    Outcome = ProvisioningOutcome.Failed,
                    Error = exception.Message,
                });
            }
        }

        return results;
    }

    /// <summary>
    /// Finds the themes to demo by reading the setup recipes the running application ships. A new
    /// theme with its own setup recipe is picked up here without any configuration change.
    /// </summary>
    private async Task<List<DemoTenantOptions>> DiscoverAsync()
    {
        // Harvested rather than taken from ISetupService: that service only exists in a shell
        // being set up, and this runs on the finished marketing shell.
        if (!_recipeHarvesters.Any())
        {
            _logger.LogWarning(
                "No recipe harvesters are registered, so no demo tenant can be discovered. Enable the OrchardCore.Recipes feature, or list demos explicitly under {Section}:DemoTenants.",
                ProvisioningOptions.SectionName);

            return [];
        }

        var recipes = new List<RecipeDescriptor>();

        foreach (var harvester in _recipeHarvesters)
        {
            recipes.AddRange((await harvester.HarvestRecipesAsync()).Where(descriptor => descriptor.IsSetupRecipe));
        }

        var demos = new List<DemoTenantOptions>();

        foreach (var recipe in recipes)
        {
            if (_options.ExcludedRecipes.Contains(recipe.Name, StringComparer.OrdinalIgnoreCase) ||
                _options.ExcludedRecipes.Contains(recipe.DisplayName ?? string.Empty, StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }

            if (_options.DemoRecipeTags.Count > 0 && !HasAnyTag(recipe, _options.DemoRecipeTags))
            {
                continue;
            }

            var slug = _slugPolicy.Slugify(recipe.Name);

            if (!_slugPolicy.IsAllowed(slug, out var reason))
            {
                _logger.LogWarning("Skipping demo for recipe {Recipe}: {Reason}", recipe.Name, reason);

                continue;
            }

            demos.Add(new DemoTenantOptions
            {
                Slug = slug,
                SiteName = string.IsNullOrWhiteSpace(recipe.DisplayName) ? recipe.Name : recipe.DisplayName,
                RecipeName = recipe.Name,
            });
        }

        return demos;
    }

    private static bool HasAnyTag(RecipeDescriptor recipe, List<string> tags)
    {
        if (recipe.Tags is null)
        {
            return false;
        }

        foreach (var tag in recipe.Tags)
        {
            if (tags.Contains(tag, StringComparer.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static string GeneratePassword()
        => "Dm!" + Convert.ToHexString(RandomNumberGenerator.GetBytes(16)) + "aA1";
}
