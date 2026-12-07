using System.ComponentModel.DataAnnotations;

namespace Web.ViewModel.Instructor;

public sealed class InstructorAnnouncementFormViewModel
{
    public int CourseId { get; set; }
    public int CourseAnnouncementId { get; set; }

    [Required(ErrorMessage = "عنوان الإعلان مطلوب.")]
    [StringLength(200, ErrorMessage = "يجب ألا يزيد عنوان الإعلان على 200 حرف.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "محتوى الإعلان مطلوب.")]
    [StringLength(8000, ErrorMessage = "يجب ألا يزيد محتوى الإعلان على 8000 حرف.")]
    public string Body { get; set; } = string.Empty;
}
