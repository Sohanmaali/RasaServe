using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using OrchardCore.Users.Models;
using OrchardCore.Users.Services;
using RasaServe.User.Helpers;
using RasaServe.User.Models;
using RasaServe.User.ViewModels;
using System.Threading.Tasks;

namespace RasaServe.User.Controllers;

public class RegistrationController : Controller
{
    private readonly IUserService _userService;
    private readonly IUserHelper _userHelper;
    private readonly RegistrationOptions _registrationOptions;

    public RegistrationController(IUserService userService, IOptions<RegistrationOptions> registrationOptions, IUserHelper userHelper)
    {
        _userService = userService;
        _registrationOptions = registrationOptions.Value;
        _userHelper = userHelper;
    }

    [HttpGet]
    [Route("Register")]
    [AllowAnonymous]
    public IActionResult Registration()
    {
        if (User.Identity.IsAuthenticated)
        {
            return Redirect("/");
        }

        return View();
    }

    [HttpPost]
    [Route("Register")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UserRegistration(RegistrationViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View("Registration", model);
        }

        // Create user here...
        if (await _userService.CreateUserAsync(
            new OrchardCore.Users.Models.User
            {
                UserName = model.UserName,
                Email = model.Email,
                EmailConfirmed = !_registrationOptions.UsersMustValidateEmail,
                IsEnabled = !_registrationOptions.UsersAreModerated,
            },
            model.Password,
            ModelState.AddModelError) is not OrchardCore.Users.Models.User user)
        {
            return View("Registration", model);
        }
        await _userHelper.CreateUserAsync(model, user.UserId);

        return RedirectToAction("Success");
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Success() => View();
}
