using System.Threading.Tasks;

using Microsoft.Extensions.Localization;

using OrchardCore.Environment.Shell;
using OrchardCore.Navigation;

namespace Restaurant.ThemeProvisioning.Navigation;

/// <summary>
/// Adds "Demo sites" to the marketing tenant's admin menu.
/// </summary>
public sealed class AdminMenu : AdminNavigationProvider
{
    private readonly ShellSettings _shellSettings;
    private readonly IStringLocalizer S;

    /// <summary>
    /// Initializes a new instance of the <see cref="AdminMenu"/> class.
    /// </summary>
    public AdminMenu(ShellSettings shellSettings, IStringLocalizer<AdminMenu> localizer)
    {
        _shellSettings = shellSettings;
        S = localizer;
    }

    /// <inheritdoc/>
    protected override ValueTask BuildAsync(NavigationBuilder builder)
    {
        // Only the marketing tenant manages demos; the same module runs on the demos themselves.
        if (!_shellSettings.IsDefaultShell())
        {
            return ValueTask.CompletedTask;
        }

        builder
            .Add(S["Configuration"], configuration => configuration
                .Add(S["Demo sites"], S["Demo sites"].PrefixPosition(), demos => demos
                    .Action("Index", "PlatformSupport", "Restaurant.ThemeProvisioning")
                    .AddClass("demosites")
                    .Id("demosites")
                    .LocalNav()));

        return ValueTask.CompletedTask;
    }
}
