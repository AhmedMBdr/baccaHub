using System.IO;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;
using Web.DAL.Entities;
using Web.DAL.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
namespace Web.BLL.ServicesImplement
{
    /// <summary>
    /// All authentication rules live here: student signup, instructor application, login, logout.
    /// Controllers only translate HTTP <-> DTOs; this service talks to ASP.NET Identity
    /// (UserManager creates users/hashes passwords, SignInManager writes the auth cookie).
    /// </summary>
    public class AuthService : IAuthService
    {
        // Instructor proof upload limits. The controller checks the same size limit first
        // (defense in depth); these values are the authoritative ones.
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
            // 1. Find the account. Unknown email -> generic failure (no user enumeration).
            var user = await _userManager.FindByEmailAsync(dto.Email);

            // 2. Status check happens BEFORE the password check on purpose:
            //    pending/rejected/deactivated users can never log in, and they cannot tell
            //    from the response whether the email or the password was wrong.
            if (user is null || user.AccountStatus != AccountStatus.Active || !user.IsActive)
            {
                return SignInResult.Failed;
            }

            // 3. Identity checks the hash and applies lockout (5 failures -> 5 minute lock,
            //    configured in Program.cs). On success it writes the auth cookie with the
            //    user's id and role claims.
            return await _signInManager.PasswordSignInAsync(dto.Email, dto.Password, dto.RememberMe, lockoutOnFailure: true);

        }

        public async Task LogoutAsync()
        {
             // Deletes the auth cookie; nothing else to clean up.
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
            // Step 1: validate the uploaded proof (extension + size). Only these four
            // extensions are accepted; the content itself is not sniffed here.
            var extension = Path.GetExtension(Path.GetFileName(fileName));
            if (!AllowedCredentialExtensions.Contains(extension) || fileLength is <= 0 or > MaxCredentialLength)
            {
                return IdentityResult.Failed(new IdentityError
                {
                    Code = "InvalidCredential",
                    Description = "ارفع ملف إثبات بصيغة PDF أو JPG أو PNG أو DOCX وبحجم لا يتجاوز 10 ميجابايت."
                });
            }

            // Step 2: defense against a caller lying about the length. Only possible
            // when the stream is seekable (normal form uploads are).
            if (credential.CanSeek && credential.Length != fileLength)
            {
                return IdentityResult.Failed(new IdentityError
                {
                    Code = "InvalidCredential",
                    Description = "تعذر التحقق من حجم ملف الإثبات."
                });
            }

            // Step 3: store the file on disk (outside wwwroot). The returned path is relative
            // and stored in User.CredentialFilePath so admins can download it later.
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

            // Step 4: create the account in PendingApproval state with NO role.
            // No role means the Instructor area stays closed until an admin approves.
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
                // No SignInAsync here: applicants land on the PendingApproval page.
                return result;
            }

            // Step 5: the user row was not created, so the uploaded file must not stay behind.
            // Cleanup failures are only logged - they leave an orphan file but no DB reference.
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
            // Step 1: create the Identity user (password hashing + policy checks happen inside).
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
                // Real reason goes to the log; the caller gets a generic message so
                // registration cannot be used to discover which emails exist.
                LogIdentityErrors("registering a student", result);
                return RegistrationFailure();
            }

            // Step 2: students need the Student role for [Authorize(Roles="Student")].
            var roleResult = await _userManager.AddToRoleAsync(user, AppRoles.Student);
            if (!roleResult.Succeeded)
            {
                // Compensating action: do not leave a role-less user behind.
                LogIdentityErrors("assigning the Student role", roleResult);
                var deleteResult = await _userManager.DeleteAsync(user);
                if (!deleteResult.Succeeded)
                {
                    LogIdentityErrors("deleting a user after role assignment failed", deleteResult);
                }

                return RegistrationFailure();
            }

            // Step 3: sign the new student in immediately (cookie written here).
            await _signInManager.SignInAsync(user, isPersistent: false);
            return result;
        }

        // Generic failure returned to callers. Identity's detailed errors are logged only,
        // which keeps registration from leaking password-policy or email-existence details.
        private static IdentityResult RegistrationFailure()
        {
            return IdentityResult.Failed(new IdentityError
            {
                Code = "RegistrationFailed",
                Description = "تعذر إنشاء الحساب. تحقق من البيانات وحاول مرة أخرى، أو سجّل الدخول إذا كان لديك حساب بالفعل."
            });
        }

        // Writes Identity's real errors to the log so developers can diagnose failures
        // without showing the details to the browser.
        private void LogIdentityErrors(string operation, IdentityResult result)
        {
            foreach (var error in result.Errors)
            {
                _logger.LogError("Identity error while {Operation}: {Code} - {Description}", operation, error.Code, error.Description);
            }
        }


    }
}
