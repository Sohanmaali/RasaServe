using Microsoft.Extensions.Options;
using OrchardCore.ResourceManagement;
using System;
using System.Collections.Generic;
using System.Text;

namespace RasaServe.Admin.Theme;

public sealed class ResourceManagementOptionsConfiguration
    : IConfigureOptions<ResourceManagementOptions>
{
    private static readonly ResourceManifest s_manifest;

    static ResourceManagementOptionsConfiguration()
    {
        s_manifest = new ResourceManifest();

        s_manifest
            .DefineScript("the-admin")
            .SetDependencies("bootstrap", "admin-main", "theme-manager", "jQuery", "Sortable")
            .SetUrl("~/RasaServe.Admin.Theme/js/theadmin/TheAdmin.min.js", "~/RasaServe.Admin.Theme/js/theadmin/TheAdmin.js")
            .SetVersion("1.0.0");

        s_manifest
            .DefineScript("admin-main")
            .SetUrl(
                "~/RasaServe.Admin.Theme/js/theadmin-main/TheAdmin-main.min.js",
                "~/RasaServe.Admin.Theme/js/theadmin-main/TheAdmin-main.js"
            )
            .SetDependencies("bootstrap", "theme-head", "js-cookie")
            .SetVersion("1.0.0");

        s_manifest
            .DefineStyle("the-admin")
            .SetUrl("~/RasaServe.Admin.Theme/css/TheAdmin.min.css", "~/RasaServe.Admin.Theme/css/TheAdmin.css")
            .SetVersion("1.0.0");
    }

    public void Configure(ResourceManagementOptions options)
    {
        options.ResourceManifests.Add(s_manifest);
    }
}
