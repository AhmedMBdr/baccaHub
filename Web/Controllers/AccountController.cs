using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.RateLimiting;
using Web.Infrastructure;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;
using Web.ViewModel;

namespace Web.Controllers
{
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

            foreach (var error in result.Errors) ModelState.AddModelError("", error.Description);

            return View(model);
        }


        [HttpGet] public IActionResult Login() => View();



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
                return Url.IsLocalUrl(returnUrl)
                    ? Redirect(returnUrl!)
                    : RedirectToAction("Index", "Home");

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
