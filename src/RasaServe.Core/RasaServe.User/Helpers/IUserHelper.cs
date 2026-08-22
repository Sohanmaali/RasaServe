using RasaServe.User.ViewModels;
using System.Threading.Tasks;

namespace RasaServe.User.Helpers;

/// <summary>
/// Provides helper methods for managing users.
/// </summary>
public interface IUserHelper
{
    /// <summary>
    /// Creates a new user asynchronously.
    /// </summary>
    /// <param name="model">The registration information for the user.</param>
    /// <param name="userId">The unique identifier of the user.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task CreateUserAsync(RegistrationViewModel model, string userId);

    Task<AccountViewModel> GetUserDetailById(string userId);
}