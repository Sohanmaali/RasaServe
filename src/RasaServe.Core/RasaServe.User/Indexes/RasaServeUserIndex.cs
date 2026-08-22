using OrchardCore.Users.Indexes;
using RasaServe.User.Models;
using System;
using System.Collections.Generic;
using System.Text;
using YesSql.Indexes;

namespace RasaServe.User.Indexes;

public class RasaServeUserIndex : MapIndex
{
    public long DocumentId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;

}

public class RasaServeUserIndexProvider : IndexProvider<RasaServeUser>
{
    public override void Describe(DescribeContext<RasaServeUser> context)
    {
        context.For<RasaServeUserIndex>()
            .Map(user =>
            {
                return new RasaServeUserIndex
                {
                    UserId = user.UserId,
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                };
            });
    }
}
