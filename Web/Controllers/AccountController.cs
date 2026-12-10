using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.RateLimiting;
using Web.Infrastructure;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;
using Web.ViewModel;

namespace Web.Controllers
{
    /// <summary>
    /// HTTP entry point for authentication. It contains no business rules:
    /// it validates the form, calls IAuthService, maps errors into ModelState,
    /// and redirects. All account rules live in AuthService.
    /// The three POSTs are rate-limited per IP and protected by the global antiforgery filter.
    /// </summary>
    public class AccountController : Controller
    {

        private readonly IAuthService _authService;
        public AccountController(IAuthService authService)
        {
            _authService = authService;
        }


        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpGet]
        public IActionResult InstructorRegistration()
        {
            return View();
        }

        // Instructor application: identity + one proof file.
        [HttpPost, ValidateAntiForgeryToken, EnableRateLimiting(SecurityConfiguration.AuthRateLimitPolicy)]
        public async Task<IActionResult> InstructorRegistration(InstructorRegistrationViewModel model, CancellationToken cancellationToken)
        {
            // 1. Data annotations (required fields, email format, password confirmation).
            if (!ModelState.IsValid) return View(model);

            // 2. Cheap size check before opening the file; AuthService re-checks it.
            if (model.Credential is null || model.Credential.Length is <= 0 or > 10 * 1024 * 1024)
            {
                ModelState.AddModelError(nameof(model.Credential), "يجب رفع ملف إثبات لا يتجاوز حجمه 10 ميجابايت.");
                return View(model);
            }

            // 3. Hand the stream to the service; it validates the extension, stores the file,
            //    and creates a PendingApproval user with no role. No sign-in happens here.
            using var credential = model.Credential.OpenReadStream();
            var result = await _authService.RegisterInstructorAsync(
                new RegisterDto
                {
                    FullName = model.FullName,
                    Email = model.Email,
                    Password = model.Password
                },
                credential,
                model.Credential.FileName,
                model.Credential.ContentType,
                model.Credential.Length,
                cancellationToken);

            // 4. Success = show the "waiting for approval" page (applicant cannot log in yet).
            if (result.Succeeded) return RedirectToAction(nameof(PendingApproval));

            // 5. Show the service's messages (file errors are specific; account errors are generic).
            foreach (var error in result.Errors) ModelState.AddModelError("", error.Description);
            return View(model);
        }

        [HttpGet]
        public IActionResult PendingApproval()
        {
            return View();
        }

        // Student registration. On success the service signs the user in, so we can
        // redirect straight to Home with a valid cookie already in place.
        [HttpPost, ValidateAntiForgeryToken, EnableRateLimiting(SecurityConfiguration.AuthRateLimitPolicy)]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var result = await _authService.RegisterAsync(
                new RegisterDto
                {
                    FullName=model.FullName,
                    Email=model.Email,
                    Password=model.Password
                });

            if (result.Succeeded) return RedirectToAction("Index", "Home");

            // Generic service failure: show messages without revealing whether the email exists.
            foreach (var error in result.Errors) ModelState.AddModelError("", error.Description);

            return View(model);
        }


        [HttpGet] public IActionResult Login() => View();



        // Login. The service refuses non-Active/deactivated accounts before checking the
        // password, and Identity applies lockout after 5 failures.
        [HttpPost, ValidateAntiForgeryToken, EnableRateLimiting(SecurityConfiguration.AuthRateLimitPolicy)]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            if (!ModelState.IsValid) return View(model);

            var result = await _authService.LoginAsync(
                new LoginDto
                {
                    Email = model.Email,
                    Password = model.Password,
                    RememberMe = model.RememberMe
                });

            if (result.Succeeded)
                // IsLocalUrl prevents an open redirect to an attacker-controlled site.
                return Url.IsLocalUrl(returnUrl)
                    ? Redirect(returnUrl!)
                    : RedirectToAction("Index", "Home");

            // Same message for "no such user", "wrong password", and "pending/rejected/
            // deactivated account". Only a real lockout is distinguished.
            ModelState.AddModelError(string.Empty,
                result.IsLockedOut
                    ? "Account locked. Try again later."
                    : "Invalid email or password");

            return View(model);
        }
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _authService.LogoutAsync();
            return RedirectToAction("Index", "Home");
        }

        public IActionResult AccessDenied() => View();


    }
}
