using Microsoft.Extensions.Options;
using OrchardCore.ResourceManagement;
using RasaServe.Resources.Constants;
using RasaServe.Theme.Marketing.Constants;
using System;
using System.Collections.Generic;
using System.Text;

namespace RasaServe.Theme.Marketing;

public sealed class ResourceManagementOptionsConfiguration : IConfigureOptions<ResourceManagementOptions>
{
    private static readonly ResourceManifest _manifest;

    static ResourceManagementOptionsConfiguration()
    {
        _manifest = new ResourceManifest();

        _manifest
           .DefineScript(MarketingResourcesNames.MarketingJs)
           .SetUrl("~/RasaServe.Theme.Marketing/js/marketing.js")
           .SetDependencies(ResourcesNames.JQuery);

        _manifest
           .DefineStyle(MarketingResourcesNames.MarketingAuthStyle)
           .SetUrl("~/RasaServe.Theme.Marketing/css/auth.css");

        _manifest
           .DefineStyle(MarketingResourcesNames.MarketingStyle)
           .SetUrl("~/RasaServe.Theme.Marketing/css/marketing.css");
    }
    public void Configure(ResourceManagementOptions options)
    {
        options.ResourceManifests.Add(_manifest);
    }
}
