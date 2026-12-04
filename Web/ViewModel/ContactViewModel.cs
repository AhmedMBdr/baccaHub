using System.ComponentModel.DataAnnotations;
using Web.BLL.DTOs;

namespace Web.ViewModel;

public sealed class ContactViewModel
{
    [Required(ErrorMessage = "اكتب موضوع الرسالة.")]
    [StringLength(200, ErrorMessage = "الموضوع يجب ألا يتجاوز 200 حرف.")]
    public string Subject { get; set; } = string.Empty;

    [Required(ErrorMessage = "اختر تصنيف الرسالة.")]
    [StringLength(50)]
    public string Category { get; set; } = "استفسار عام";

    [Required(ErrorMessage = "اكتب نص الرسالة.")]
    [StringLength(3000, ErrorMessage = "الرسالة يجب ألا تتجاوز 3000 حرف.")]
    public string Message { get; set; } = string.Empty;

    [StringLength(150, ErrorMessage = "الاسم يجب ألا يتجاوز 150 حرفًا.")]
    public string? GuestName { get; set; }

    [EmailAddress(ErrorMessage = "أدخل بريدًا إلكترونيًا صالحًا.")]
    [StringLength(254, ErrorMessage = "البريد الإلكتروني طويل جدًا.")]
    public string? GuestEmail { get; set; }

    public IReadOnlyList<SupportTicketDto> Tickets { get; set; } = Array.Empty<SupportTicketDto>();
}
