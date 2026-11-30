using System;
using System.Collections.Generic;
using System.Text;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;
using Web.DAL.Entites;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
namespace Web.BLL.ServicesImplement
{
    public class AuthService : IAuthService
    {


        private readonly UserManager<User> _userManager;
        private readonly SignInManager<User> _signInManager;
        private readonly ILogger<AuthService> _logger;
        public AuthService(
            UserManager<User> userManager,
            SignInManager<User> signInManager,
            ILogger<AuthService> logger
            )
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _logger = logger;
        }
        public async Task<SignInResult> LoginAsync(LoginDto dto)
        {

            return await _signInManager.PasswordSignInAsync(dto.Email, dto.Password, dto.RememberMe, lockoutOnFailure: true);

        }

        public async Task LogoutAsync()
        {
             await _signInManager.SignOutAsync();
        }

        public async Task<IdentityResult> RegisterAsync(RegisterDto dto)
        {
            var user = new User
            {
                UserName = dto.Email,
                Email=dto.Email,
                FullName=dto.FullName,
                CreatedAt = DateTime.UtcNow
            };

            var result = await _userManager.CreateAsync(user, dto.Password);
            if (result.Succeeded)
            {
                var roleResult = await _userManager.AddToRoleAsync(user, AppRoles.Student);
                if (!roleResult.Succeeded)
                {
                    LogIdentityErrors("assigning the Student role", roleResult);
                    var deleteResult = await _userManager.DeleteAsync(user);
                    if (!deleteResult.Succeeded)
                    {
                        LogIdentityErrors("deleting a user after role assignment failed", deleteResult);
                    }

                    return roleResult;
                }

                await _signInManager.SignInAsync(user, isPersistent: false);
            }

            return result;


        }

        private void LogIdentityErrors(string operation, IdentityResult result)
        {
            foreach (var error in result.Errors)
            {
                _logger.LogError("Identity error while {Operation}: {Code} - {Description}", operation, error.Code, error.Description);
            }
        }


    }
}
