using System;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using OrchardCore.Environment.Shell.Configuration;
using OrchardCore.Modules;
using OrchardCore.Navigation;
using OrchardCore.Setup.Events;

using Restaurant.ThemeProvisioning.Configuration;
using Restaurant.ThemeProvisioning.Middleware;
using Restaurant.ThemeProvisioning.Navigation;
using Restaurant.ThemeProvisioning.Services;

namespace Restaurant.ThemeProvisioning
{
    /// <summary>
    /// Provisioning and demo-tenant lockdown.
    /// </summary>
    public sealed class Startup : StartupBase
    {
        private readonly IShellConfiguration _shellConfiguration;

        /// <summary>
        /// Initializes a new instance of the <see cref="Startup"/> class.
        /// </summary>
        public Startup(IShellConfiguration shellConfiguration)
        {
            _shellConfiguration = shellConfiguration;
        }

        /// <summary>
        /// Runs ahead of the other modules so the lockdown wraps everything they add.
        /// </summary>
        public override int Order => -1000;

        /// <inheritdoc/>
        public override void ConfigureServices(IServiceCollection services)
        {
            services.Configure<SupportAccessOptions>(
                _shellConfiguration.GetSection(SupportAccessOptions.SectionName));

            services.Configure<ProvisioningOptions>(
                _shellConfiguration.GetSection(ProvisioningOptions.SectionName));

            services.AddMemoryCache();
            services.AddScoped<ISupportTokenService, SupportTokenService>();

            services.AddSingleton<ISlugPolicy, SlugPolicy>();
            services.AddSingleton<DemoSeedingState>();
            services.AddScoped<ITenantProvisioner, TenantProvisioner>();
            services.AddScoped<IDemoTenantSeeder, DemoTenantSeeder>();
            services.AddScoped<ISetupEventHandler, DemoSeedingSetupEventHandler>();
            services.AddScoped<IModularTenantEvents, DemoSeedingTenantEvents>();
            services.AddNavigationProvider<AdminMenu>();
        }

        /// <inheritdoc/>
        public override void Configure(IApplicationBuilder builder, IEndpointRouteBuilder routes, IServiceProvider serviceProvider)
        {
            builder.UseMiddleware<DemoLockdownMiddleware>();
        }
    }
}
