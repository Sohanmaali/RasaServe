using Microsoft.Extensions.DependencyInjection;
using OrchardCore.Data;
using OrchardCore.Data.Migration;
using OrchardCore.Modules;
using RasaServe.User.Helpers;
using RasaServe.User.Indexes;

namespace RasaServe.User
{
    public sealed class Startup : StartupBase
    {
        public override void ConfigureServices(IServiceCollection services)
        {
            services.AddDataMigration<Migrations>();
            services.AddResourceConfiguration<ResourceManagementOptionsConfiguration>();
            services.AddIndexProvider<RasaServeUserIndexProvider>();
            services.AddScoped<IUserHelper, UserHelper>();
        }

    }
}
