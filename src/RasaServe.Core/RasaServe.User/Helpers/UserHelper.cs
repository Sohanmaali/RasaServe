using OrchardCore.Users.Services;
using RasaServe.User.Indexes;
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
    private readonly IUserService _userService;

    public UserHelper(ISession session, IUserService userService)
    {
        _session = session;
        _userService = userService;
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

    public async Task<AccountViewModel> GetUserDetailById(string userId)
    {
        var user = await _session.QueryIndex<RasaServeUserIndex>().Where(x => x.UserId == userId).FirstOrDefaultAsync();

        if (user == null) return null;

        var orUser = await _userService.GetUserAsync(user.UserId);

        if (orUser == null) return null;

        var modal = new AccountViewModel
        {
            FirstName = user.FirstName,
            LastName = user.LastName,
            //MobileNumber = orUser.MobileNumber,
            UserName = orUser.UserName,
        };

        return modal;
    }
}
