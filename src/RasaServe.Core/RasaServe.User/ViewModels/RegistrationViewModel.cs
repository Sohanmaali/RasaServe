using System.ComponentModel.DataAnnotations;

namespace RasaServe.User.ViewModels;

public class RegistrationViewModel
{
    [Display(Name = "Username")]
    [StringLength(64, MinimumLength = 3)]
    public required string UserName { get; set; }

    [Display(Name = "First name")]
    [StringLength(64)]
    public required string FirstName { get; set; }

    [Display(Name = "Last name")]
    [StringLength(64)]
    public required string LastName { get; set; }

    [Display(Name = "Email address")]
    [EmailAddress]
    public required string Email { get; set; }

    [Display(Name = "Mobile number")]
    [RegularExpression(@"^\d{10}$", ErrorMessage = "The mobile number must be 10 digits.")]
    public required string MobileNumber { get; set; }

    [Display(Name = "Password")]
    [DataType(DataType.Password)]
    public required string Password { get; set; }

    [Display(Name = "Confirm password")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "The password and confirmation password do not match.")]
    public required string ConfirmPassword { get; set; }
}
