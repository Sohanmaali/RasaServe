using OrchardCore.Data.Migration;
using RasaServe.User.Indexes;
using System;
using System.Threading.Tasks;
using YesSql.Sql;

namespace RasaServe.User;

public sealed class Migrations : DataMigration
{

    public async Task<int> CreateAsync()
    {

        await SchemaBuilder.CreateMapIndexTableAsync<RasaServeUserIndex>(table => table
            .Column<string>(nameof(RasaServeUserIndex.FirstName))
            .Column<string>(nameof(RasaServeUserIndex.LastName))
            .Column<string>(nameof(RasaServeUserIndex.UserId))
        );
        return 1;
    }

}
