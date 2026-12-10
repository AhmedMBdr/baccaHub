using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace Web.ViewModel;

public sealed class InstructorRegistrationViewModel
{
    // The uploaded proof is required here and re-validated in AuthService
    // (extension + size). Accepted: .pdf, .jpg, .png, .docx, max 10 MB.

    [Required, Display(Name = "الاسم بالكامل")]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, Display(Name = "البريد الإلكتروني")]
    public string Email { get; set; } = string.Empty;

    [Required, DataType(DataType.Password), Display(Name = "كلمة المرور")]
    public string Password { get; set; } = string.Empty;

    [Required, Compare(nameof(Password), ErrorMessage = "كلمتا المرور غير متطابقتين."), DataType(DataType.Password), Display(Name = "تأكيد كلمة المرور")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Required, Display(Name = "السيرة الذاتية أو الشهادة أو معرض الأعمال")]
    public IFormFile? Credential { get; set; }
}
