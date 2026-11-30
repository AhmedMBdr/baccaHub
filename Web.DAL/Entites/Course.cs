using System;
using System.Collections.Generic;
using System.Text;

namespace Web.DAL.Entites
{
    public class Course
    {
        public int CourseId { get; set; }
        public string Title { get; set; }
        public string? Descripation { get; set; }
        public decimal price { get; set; }
        public string? ImageURL { get; set; }
        public int CategoryId { get; set; }
        public string InstructorId { get; set; }
        public Category Category { get; set; }

        public User Instructor { get; set; }

        public DateTime CreatedAt { get; set; }
        public bool IsPublished { get; set; }
        public List<Lesson> Lessons { get; set; } = new List<Lesson>();
        public List<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
        public List<Review> Reviews { get; set; } = new List<Review>();
        public List<Payment> Payments { get; set; } = new List<Payment>();

    }
}
