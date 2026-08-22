using System.Threading.Tasks;

using Microsoft.AspNetCore.Http;

using OrchardCore.Admin;
using OrchardCore.DisplayManagement.Theming;

namespace RasaServe.Admin.Theme.Selectors;

/// <summary>
/// Falls back to the RasaServe admin theme on every admin request of every tenant.
/// </summary>
/// <remarks>
/// Recipes set the admin theme explicitly, and <c>AdminThemeSelector</c> returns that choice at
/// priority 100. This selector sits below it, so a tenant that was set up from a recipe which never
/// picked an admin theme still lands on the RasaServe one instead of the stock Orchard admin.
/// </remarks>
public sealed class RasaServeAdminThemeSelector : IThemeSelector
{
    /// <summary>
    /// The feature id of the RasaServe admin theme.
    /// </summary>
    public const string ThemeName = "RasaServe.Admin.Theme";

    private readonly IHttpContextAccessor _httpContextAccessor;

    /// <summary>
    /// Initializes a new instance of the <see cref="RasaServeAdminThemeSelector"/> class.
    /// </summary>
    public RasaServeAdminThemeSelector(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    /// <inheritdoc/>
    public Task<ThemeSelectorResult> GetThemeAsync()
    {
        var httpContext = _httpContextAccessor.HttpContext;

        if (httpContext is null || !AdminAttribute.IsApplied(httpContext))
        {
            return Task.FromResult<ThemeSelectorResult>(null);
        }

        return Task.FromResult(new ThemeSelectorResult
        {
            // Below AdminThemeSelector (100) so an explicitly configured admin theme still wins.
            Priority = 90,
            ThemeName = ThemeName,
        });
    }
}
