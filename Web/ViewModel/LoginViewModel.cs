using System.ComponentModel.DataAnnotations;

namespace Web.ViewModel
{
    public class LoginViewModel
    {
        // Client-side/model-binding validation only. The real rules (status, lockout,
        // password hash) live in AuthService.LoginAsync.

        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required, DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Remember me")]
        public bool RememberMe { get; set; }
    }
}
