using System.IO;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;
using Web.DAL.Entities;
using Web.DAL.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
namespace Web.BLL.ServicesImplement
{
    public class AuthService : IAuthService
    {
        private const long MaxCredentialLength = 10 * 1024 * 1024;
        private static readonly HashSet<string> AllowedCredentialExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".pdf", ".jpg", ".png", ".docx"
        };

        private readonly UserManager<User> _userManager;
        private readonly SignInManager<User> _signInManager;
        private readonly ILogger<AuthService> _logger;
        private readonly IInstructorDocumentStorage _instructorDocumentStorage;
        public AuthService(
            UserManager<User> userManager,
            SignInManager<User> signInManager,
            ILogger<AuthService> logger,
            IInstructorDocumentStorage instructorDocumentStorage
            )
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _logger = logger;
            _instructorDocumentStorage = instructorDocumentStorage;
        }
        public async Task<SignInResult> LoginAsync(LoginDto dto)
        {
            var user = await _userManager.FindByEmailAsync(dto.Email);
            if (user is null || user.AccountStatus != AccountStatus.Active || !user.IsActive)
            {
                return SignInResult.Failed;
            }
            return await _signInManager.PasswordSignInAsync(dto.Email, dto.Password, dto.RememberMe, lockoutOnFailure: true);

        }

        public async Task LogoutAsync()
        {
             await _signInManager.SignOutAsync();
        }

        public async Task<IdentityResult> RegisterInstructorAsync(
            RegisterDto dto,
            Stream credential,
            string fileName,
            string contentType,
            long fileLength,
            CancellationToken cancellationToken = default)
        {
            var extension = Path.GetExtension(Path.GetFileName(fileName));
            if (!AllowedCredentialExtensions.Contains(extension) || fileLength is <= 0 or > MaxCredentialLength)
            {
                return IdentityResult.Failed(new IdentityError
                {
                    Code = "InvalidCredential",
                    Description = "ارفع ملف إثبات بصيغة PDF أو JPG أو PNG أو DOCX وبحجم لا يتجاوز 10 ميجابايت."
                });
            }

            if (credential.CanSeek && credential.Length != fileLength)
            {
                return IdentityResult.Failed(new IdentityError
                {
                    Code = "InvalidCredential",
                    Description = "تعذر التحقق من حجم ملف الإثبات."
                });
            }

            string credentialPath;
            try
            {
                credentialPath = await _instructorDocumentStorage.SaveAsync(
                    credential,
                    Path.GetFileName(fileName),
                    contentType,
                    cancellationToken);
            }
            catch (IOException exception)
            {
                _logger.LogError(exception, "Saving an instructor credential failed.");
                return IdentityResult.Failed(new IdentityError
                {
                    Code = "CredentialStorageFailure",
                    Description = "تعذر حفظ ملف الإثبات. حاول مرة أخرى."
                });
            }
            catch (UnauthorizedAccessException exception)
            {
                _logger.LogError(exception, "Saving an instructor credential was denied.");
                return IdentityResult.Failed(new IdentityError
                {
                    Code = "CredentialStorageFailure",
                    Description = "تعذر حفظ ملف الإثبات. حاول مرة أخرى."
                });
            }

            var user = new User
            {
                UserName = dto.Email,
                Email = dto.Email,
                FullName = dto.FullName,
                CredentialFilePath = credentialPath,
                CredentialOriginalFileName = Path.GetFileName(fileName),
                AccountStatus = AccountStatus.PendingApproval,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var result = await _userManager.CreateAsync(user, dto.Password);
            if (result.Succeeded)
            {
                return result;
            }

            try
            {
                await _instructorDocumentStorage.DeleteAsync(credentialPath, cancellationToken);
            }
            catch (IOException exception)
            {
                _logger.LogError(exception, "Removing an unused instructor credential failed.");
            }
            catch (UnauthorizedAccessException exception)
            {
                _logger.LogError(exception, "Removing an unused instructor credential was denied.");
            }

            LogIdentityErrors("registering an instructor", result);
            return RegistrationFailure();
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
            if (!result.Succeeded)
            {
                LogIdentityErrors("registering a student", result);
                return RegistrationFailure();
            }

            var roleResult = await _userManager.AddToRoleAsync(user, AppRoles.Student);
            if (!roleResult.Succeeded)
            {
                LogIdentityErrors("assigning the Student role", roleResult);
                var deleteResult = await _userManager.DeleteAsync(user);
                if (!deleteResult.Succeeded)
                {
                    LogIdentityErrors("deleting a user after role assignment failed", deleteResult);
                }

                return RegistrationFailure();
            }

            await _signInManager.SignInAsync(user, isPersistent: false);
            return result;
        }

        private static IdentityResult RegistrationFailure()
        {
            return IdentityResult.Failed(new IdentityError
            {
                Code = "RegistrationFailed",
                Description = "تعذر إنشاء الحساب. تحقق من البيانات وحاول مرة أخرى، أو سجّل الدخول إذا كان لديك حساب بالفعل."
            });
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
