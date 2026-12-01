using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Web.BLL.ServicesInterfaces;
using Web.DAL.Entites;

namespace Web.BLL.ServicesImplement
{
    public class IdentitySeedService : IIdentitySeedService
    {
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly UserManager<User> _userManager;
        private readonly ILogger<IdentitySeedService> _logger;

        public IdentitySeedService(
            RoleManager<IdentityRole> roleManager,
            UserManager<User> userManager,
            ILogger<IdentitySeedService> logger)
        {
            _roleManager = roleManager;
            _userManager = userManager;
            _logger = logger;
        }

        public async Task SeedAsync(string? email, string? password, string? fullName)
        {
            await EnsureRoleAsync(AppRoles.Admin);
            await EnsureRoleAsync(AppRoles.Student);
            await RemoveLegacyInstructorRoleAsync();

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                _logger.LogWarning("Admin seeding skipped because AdminSeed:Email or AdminSeed:Password is not configured.");
                return;
            }

            email = email.Trim();
            var existingUser = await _userManager.FindByEmailAsync(email);
            if (existingUser is not null)
            {
                if (!await _userManager.IsInRoleAsync(existingUser, AppRoles.Admin))
                {
                    _logger.LogWarning("The configured admin seed email belongs to a non-admin user; the account was not promoted.");
                }

                return;
            }

            var user = new User
            {
                UserName = email,
                Email = email,
                FullName = string.IsNullOrWhiteSpace(fullName) ? "مدير المنصة" : fullName.Trim(),
                CreatedAt = DateTime.UtcNow
            };

            var createResult = await _userManager.CreateAsync(user, password);
            if (!createResult.Succeeded)
            {
                LogIdentityErrors("creating the admin seed user", createResult);
                return;
            }

            var roleResult = await _userManager.AddToRoleAsync(user, AppRoles.Admin);
            if (!roleResult.Succeeded)
            {
                LogIdentityErrors("assigning the Admin role to the seed user", roleResult);
                var deleteResult = await _userManager.DeleteAsync(user);
                if (!deleteResult.Succeeded)
                {
                    LogIdentityErrors("deleting the seed user after role assignment failed", deleteResult);
                }
            }
        }

        private async Task RemoveLegacyInstructorRoleAsync()
        {
            const string legacyRole = "Instructor";
            if (!await _roleManager.RoleExistsAsync(legacyRole))
            {
                return;
            }

            foreach (var user in await _userManager.GetUsersInRoleAsync(legacyRole))
            {
                var removeResult = await _userManager.RemoveFromRoleAsync(user, legacyRole);
                if (!removeResult.Succeeded)
                {
                    LogIdentityErrors("removing the legacy Instructor role", removeResult);
                    throw new InvalidOperationException("Legacy Instructor role cleanup failed.");
                }

                if (!await _userManager.IsInRoleAsync(user, AppRoles.Admin))
                {
                    var studentResult = await _userManager.AddToRoleAsync(user, AppRoles.Student);
                    if (!studentResult.Succeeded)
                    {
                        LogIdentityErrors("assigning Student role to a legacy Instructor", studentResult);
                        throw new InvalidOperationException("Legacy Instructor role cleanup failed.");
                    }
                }
            }

            var deleteResult = await _roleManager.DeleteAsync(await _roleManager.FindByNameAsync(legacyRole)
                ?? throw new InvalidOperationException("Legacy Instructor role disappeared during cleanup."));
            if (!deleteResult.Succeeded)
            {
                LogIdentityErrors("deleting the legacy Instructor role", deleteResult);
                throw new InvalidOperationException("Legacy Instructor role cleanup failed.");
            }
        }

        private async Task EnsureRoleAsync(string roleName)
        {
            if (await _roleManager.RoleExistsAsync(roleName))
            {
                return;
            }

            var result = await _roleManager.CreateAsync(new IdentityRole(roleName));
            if (!result.Succeeded)
            {
                LogIdentityErrors($"creating the {roleName} role", result);
                throw new InvalidOperationException($"Identity role '{roleName}' could not be created.");
            }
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