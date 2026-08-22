using Microsoft.Extensions.DependencyInjection;

using OrchardCore.Modules;
using OrchardCore.ResourceManagement;

namespace RasaServe.Theme.Restaurant.Saffron;

/// <summary>
/// Saffron theme startup.
/// </summary>
public sealed class Startup : StartupBase
{
    /// <inheritdoc/>
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddResourceConfiguration<ResourceManagementOptionsConfiguration>();
    }
}
