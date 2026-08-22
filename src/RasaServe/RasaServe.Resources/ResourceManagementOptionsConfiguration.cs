using Microsoft.Extensions.Options;
using OrchardCore.ResourceManagement;
using RasaServe.Resources.Constants;
using System;
using System.Collections.Generic;
using System.Text;

namespace RasaServe.Resources;

public sealed class ResourceManagementOptionsConfiguration
    : IConfigureOptions<ResourceManagementOptions>
{
    private static readonly ResourceManifest _manifest;
    private static readonly string ScriptsRoot = "~/RasaServe.User/Scripts";
    private static readonly string CssRoot = "~/RasaServe.User/css";

    static ResourceManagementOptionsConfiguration()
    {
        _manifest = new ResourceManifest();

        _manifest
           .DefineScript(ResourcesNames.JqueryValidation)
           .SetUrl(ScriptsRoot + "/jquery-validation" + "/jquery.validate.min.js", ScriptsRoot + "/jquery-validation" + "/jquery.validate.js")
           .SetDependencies(ResourcesNames.JQuery, ResourcesNames.Bootstrap); ;

        _manifest
           .DefineStyle(ResourcesNames.JqueryValidation)
           .SetUrl(CssRoot + "/font-awesome" + "/all.min.css");
    }
    public void Configure(ResourceManagementOptions options)
    {
        options.ResourceManifests.Add(_manifest);
    }
}
