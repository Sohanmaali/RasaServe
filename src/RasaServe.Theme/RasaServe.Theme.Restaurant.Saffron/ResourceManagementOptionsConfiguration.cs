using Microsoft.Extensions.Options;

using OrchardCore.ResourceManagement;

using RasaServe.Theme.Restaurant.Saffron.Constants;

namespace RasaServe.Theme.Restaurant.Saffron;

/// <summary>
/// Registers the Saffron stylesheet and script with the resource manager.
/// </summary>
public sealed class ResourceManagementOptionsConfiguration : IConfigureOptions<ResourceManagementOptions>
{
    private static readonly ResourceManifest _manifest;

    static ResourceManagementOptionsConfiguration()
    {
        _manifest = new ResourceManifest();

        _manifest
            .DefineStyle(SaffronResourcesNames.SaffronStyle)
            .SetUrl("~/RasaServe.Theme.Restaurant.Saffron/css/saffron.css");

        _manifest
            .DefineScript(SaffronResourcesNames.SaffronJs)
            .SetUrl("~/RasaServe.Theme.Restaurant.Saffron/js/saffron.js");
    }

    /// <inheritdoc/>
    public void Configure(ResourceManagementOptions options)
    {
        options.ResourceManifests.Add(_manifest);
    }
}
