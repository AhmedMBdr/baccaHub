using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Web.BLL.ServicesInterfaces;
using Web.DAL.Entities;
using Web.DAL.Enums;

namespace Web.BLL.ServicesImplement
{
    /// <summary>
    /// Startup seeding: creates the Admin/Student/Instructor roles and optional demo accounts
    /// from configuration. Runs once per app start inside a DI scope (see Program.cs).
    /// Every branch is idempotent - restarting never duplicates or escalates accounts.
    /// </summary>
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

        public async Task SeedAsync(
            string? email,
            string? password,
            string? fullName,
            string? instructorEmail = null,
            string? instructorPassword = null,
            string? instructorFullName = null)
        {
            // 1. Roles must exist before any AddToRoleAsync call anywhere in the app.
            await EnsureRoleAsync(AppRoles.Admin);
            await EnsureRoleAsync(AppRoles.Student);
            await EnsureRoleAsync(AppRoles.Instructor);

            // 2. Optional demo instructor (Active + Instructor role immediately).
            await SeedInstructorAsync(instructorEmail, instructorPassword, instructorFullName);

            // 3. Optional admin. Both values are required; otherwise skip with a warning.
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                _logger.LogWarning("Admin seeding skipped because AdminSeed:Email or AdminSeed:Password is not configured.");
                return;
            }

            email = email.Trim();
            var existingUser = await _userManager.FindByEmailAsync(email);
            if (existingUser is not null)
            {
                // Safety: configuration must never silently promote an existing account.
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
                // Roll back the half-created account (no admin role = useless account).
                LogIdentityErrors("assigning the Admin role to the seed user", roleResult);
                var deleteResult = await _userManager.DeleteAsync(user);
                if (!deleteResult.Succeeded)
                {
                    LogIdentityErrors("deleting the seed user after role assignment failed", deleteResult);
                }
            }
        }

        // Demo instructor seed. Unlike an applicant, this account is created Active
        // with the Instructor role immediately (it is a developer convenience).
        private async Task SeedInstructorAsync(string? email, string? password, string? fullName)
        {
            if (string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(password))
            {
                return;
            }

            // Half-configured instructor seed is ignored instead of creating a broken account.
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                _logger.LogWarning("Instructor seeding skipped because InstructorSeed:Email and InstructorSeed:Password must both be configured.");
                return;
            }

            email = email.Trim();
            var existingUser = await _userManager.FindByEmailAsync(email);
            if (existingUser is not null)
            {
                if (!await _userManager.IsInRoleAsync(existingUser, AppRoles.Instructor))
                {
                    _logger.LogWarning("The configured instructor seed email belongs to an account without the Instructor role; the account was not promoted.");
                }

                return;
            }

            var user = new User
            {
                UserName = email,
                Email = email,
                FullName = string.IsNullOrWhiteSpace(fullName) ? "مدرب تجريبي" : fullName.Trim(),
                AccountStatus = AccountStatus.Active,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var createResult = await _userManager.CreateAsync(user, password);
            if (!createResult.Succeeded)
            {
                LogIdentityErrors("creating the instructor seed user", createResult);
                return;
            }

            var roleResult = await _userManager.AddToRoleAsync(user, AppRoles.Instructor);
            if (!roleResult.Succeeded)
            {
                LogIdentityErrors("assigning the Instructor role to the seed user", roleResult);
                var deleteResult = await _userManager.DeleteAsync(user);
                if (!deleteResult.Succeeded)
                {
                    LogIdentityErrors("deleting the instructor seed user after role assignment failed", deleteResult);
                }
            }
        }

        // Creates the role if it is missing. A failure here is fatal: without roles,
        // every [Authorize(Roles=...)] check would silently lock users out.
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