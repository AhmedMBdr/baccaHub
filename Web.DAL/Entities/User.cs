using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Text;
using Web.DAL.Enums;

namespace Web.DAL.Entities
{
    /// <summary>
    /// One table for every kind of account (student, instructor, admin).
    /// IdentityUser already provides Id, UserName, Email, PasswordHash, SecurityStamp,
    /// LockoutEnd, EmailConfirmed, etc. Everything below is BaccaHub-specific.
    /// </summary>
    public class User: IdentityUser
    {
        // Display name shown across the UI (required, max 100 - see UserConfig).
        public string FullName { get; set; }

        // Workflow state of the account. PendingApproval/Rejected are used for the
        // instructor application flow; Deactivated stops logins. Checked in AuthService.LoginAsync.
        public AccountStatus AccountStatus { get; set; } = AccountStatus.Active;

        // Quick login switch, separate from the workflow state above.
        public bool IsActive { get; set; } = true;

        // Public instructor profile fields.
        public string? Bio { get; set; }
        public string? Headline { get; set; }
        public string? PortfolioUrl { get; set; }

        // Proof uploaded during instructor registration. The path points at App_Data/InstructorDocs
        // (never wwwroot) and is served to admins through UsersController.GetCredential only.
        public string? CredentialFilePath { get; set; }
        public string? CredentialOriginalFileName { get; set; }

        // Why an instructor application or course was rejected.
        public string? RejectionReason { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties. EF uses these for relationship mapping; the app usually
        // queries with projections instead of loading the whole graph.
        public List<Review> Reviews { get; set; } = new List<Review>();                 // reviews this user wrote (as student)
        public List<Enrollment> Enrollments { get; set; } = new List<Enrollment>();      // courses this user bought (as student)
        public List<Course> CreatedCourses { get; set; } = new List<Course>();           // courses this user owns (as instructor)
        public List<InstructorReview> ReceivedInstructorReviews { get; set; } = new List<InstructorReview>(); // reviews about them (as instructor)
        public List<InstructorReview> WrittenInstructorReviews { get; set; } = new List<InstructorReview>();  // reviews they wrote (as student)
        public List<PayoutRequest> PayoutRequests { get; set; } = new List<PayoutRequest>();
        public List<Notification> Notifications { get; set; } = new List<Notification>();
    }
}
