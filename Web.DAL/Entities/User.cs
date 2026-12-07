using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Text;
using Web.DAL.Enums;

namespace Web.DAL.Entities
{
    public class User: IdentityUser
    {
        // Admin---Student
        
        public string FullName { get; set; }
        
        public AccountStatus AccountStatus { get; set; } = AccountStatus.Active;
        public bool IsActive { get; set; } = true;
        public string? Bio { get; set; }
        public string? Headline { get; set; }
        public string? PortfolioUrl { get; set; }
        public string? CredentialFilePath { get; set; }
        public string? CredentialOriginalFileName { get; set; }
        public string? RejectionReason { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public List<Review> Reviews { get; set; } = new List<Review>();
        public List<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
        public List<Course> CreatedCourses { get; set; } = new List<Course>();
        public List<InstructorReview> ReceivedInstructorReviews { get; set; } = new List<InstructorReview>();
        public List<InstructorReview> WrittenInstructorReviews { get; set; } = new List<InstructorReview>();
        public List<PayoutRequest> PayoutRequests { get; set; } = new List<PayoutRequest>();
        public List<Notification> Notifications { get; set; } = new List<Notification>();
    }
}
