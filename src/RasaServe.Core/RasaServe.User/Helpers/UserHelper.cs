using RasaServe.User.Models;
using RasaServe.User.ViewModels;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using YesSql;

namespace RasaServe.User.Helpers;

public class UserHelper : IUserHelper
{
    private readonly ISession _session;

    public UserHelper(ISession session)
    {
        _session = session;
    }
    public async Task CreateUserAsync(RegistrationViewModel model, string userId)
    {
        var rasaServeUser = new RasaServeUser
        {
            UserId = userId,
            FirstName = model.FirstName,
            LastName = model.LastName,
        };

        await _session.SaveAsync(rasaServeUser);
    }
}
