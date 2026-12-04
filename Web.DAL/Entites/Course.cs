using System;
using System.Collections.Generic;
using System.Text;
using Web.DAL.Enums;

namespace Web.DAL.Entites
{
    public class Course
    {
        public int CourseId { get; set; }
        public string Title { get; set; }
        public string? Descripation { get; set; }
        public string? ImageURL { get; set; }
        public int CategoryId { get; set; }
        public Category Category { get; set; }
        public string? InstructorId { get; set; }
        public User? Instructor { get; set; }

        public DateTime CreatedAt { get; set; }
        public bool IsPublished { get; set; }
        public decimal Price { get; set; } = 0m;
        public decimal? DiscountPrice { get; set; }
        public ContentApprovalStatus ApprovalStatus { get; set; } = ContentApprovalStatus.Draft;
        public string? RejectionReason { get; set; }
        public DateTime? ApprovedAt { get; set; }
        public List<Lesson> Lessons { get; set; } = new List<Lesson>();
        public List<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
        public List<Review> Reviews { get; set; } = new List<Review>();
        public List<Coupon> Coupons { get; set; } = new List<Coupon>();
        public List<CourseAnnouncement> Announcements { get; set; } = new List<CourseAnnouncement>();
        public List<DiscussionPost> DiscussionPosts { get; set; } = new List<DiscussionPost>();
    }
}
