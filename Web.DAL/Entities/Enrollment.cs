using System;
using System.Collections.Generic;
using System.Text;

namespace Web.DAL.Entities
{
    public class Enrollment
    {
        public int EnrollmentId { get; set; }
        public string UserId { get; set; }
        public int CourseId { get; set; }
        public DateTime EnrollmentDate { get; set; }
        public string statues { get; set; }
        public User User { get; set; }
        public Course Course { get; set; }
        public List<LessonProgress> LessonProgresses { get; set; } = new List<LessonProgress>();
        public List<QuizAttempt> QuizAttempts { get; set; } = new List<QuizAttempt>();

    }
}
