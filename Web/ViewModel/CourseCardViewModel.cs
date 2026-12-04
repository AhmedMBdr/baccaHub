namespace Web.ViewModel
{
    public class CourseCardViewModel
    {
        public int CourseId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Descripation { get; set; }
        public string? ImageURL { get; set; }
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public int LessonCount { get; set; }
        public decimal? AverageRating { get; set; }
        public int ReviewCount { get; set; }
        public decimal Price { get; set; }
        public decimal? DiscountPrice { get; set; }
        public bool IsPaid => Price > 0m;
        public decimal EffectivePrice => IsPaid && DiscountPrice is > 0m && DiscountPrice < Price ? DiscountPrice.Value : Price;
        public string CoverClass { get; set; } = string.Empty;
    }
}
