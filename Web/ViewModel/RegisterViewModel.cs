using System.ComponentModel.DataAnnotations;

namespace Web.ViewModel
{
    public class RegisterViewModel
    {
        // Validation here only stops obviously bad input before the service call.
        // Password policy (length/upper/lower/digit/symbol) is enforced by Identity.

        [Required, Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required, DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [DataType(DataType.Password), Display(Name = "Confirm Password")]
        [Compare("Password", ErrorMessage = "Passwords do not match")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
