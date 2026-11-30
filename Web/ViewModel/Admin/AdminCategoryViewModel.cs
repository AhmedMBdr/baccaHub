using System.ComponentModel.DataAnnotations;

namespace Web.ViewModel.Admin
{
    public class AdminCategoryViewModel
    {
        public int CategoryId { get; set; }

        [Required(ErrorMessage = "اسم التصنيف مطلوب.")]
        [StringLength(100, ErrorMessage = "يجب ألا يزيد اسم التصنيف على 100 حرف.")]
        public string CategoryName { get; set; } = string.Empty;

        [Required(ErrorMessage = "وصف التصنيف مطلوب.")]
        [StringLength(2000, ErrorMessage = "يجب ألا يزيد وصف التصنيف على 2000 حرف.")]
        public string Descripation { get; set; } = string.Empty;
    }
}