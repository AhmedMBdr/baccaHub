namespace Web.Helpers
{
    public static class CourseCardStyles
    {
        private static readonly string[] IconClasses = ["purple", "blue", "orange", "green"];
        private static readonly string[] CoverClasses = ["cover-purple", "cover-blue", "cover-orange", "cover-green", "cover-dark", "cover-pink"];

        public static string IconClass(int categoryId) => IconClasses[categoryId % IconClasses.Length];

        public static string CoverClass(int courseId) => CoverClasses[Math.Abs(courseId % CoverClasses.Length)];
    }
}
