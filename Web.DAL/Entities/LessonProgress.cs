using System;
using System.Collections.Generic;
using System.Text;

namespace Web.DAL.Entities
{
    public class LessonProgress
    {
        public int LessonProgressId { get; set; }
        public int EnrollmentId { get; set; }
        public int LessonId { get; set; }
        public bool IsCompleted { get; set; }
        public DateTime? CompletedAt { get; set; }
        public Enrollment Enrollment { get; set; }
        public Lesson Lesson { get; set; }
    }
}
