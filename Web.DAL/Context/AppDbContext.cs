using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Web.DAL.Entities;

namespace Web.DAL.Context
{
    /// <summary>
    /// The single EF Core context for the whole app.
    /// Inheriting from IdentityDbContext&lt;User&gt; brings in every ASP.NET Identity table
    /// (AspNetUsers, AspNetRoles, AspNetUserRoles, ...) in addition to the domain DbSets below.
    /// Registered as scoped in Program.cs: one HTTP request = one context instance.
    /// </summary>
    public class AppDbContext: IdentityDbContext<User>
    {


        public AppDbContext(DbContextOptions<AppDbContext>options):base(options)
        {
            
        }
     
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Identity's own mappings (table names, indexes, keys) must be applied first.
            base.OnModelCreating(modelBuilder);

            // Picks up every IEntityTypeConfiguration in Web.DAL (Web.DAL/Configurations/*):
            // max lengths, indexes, check constraints, cascade rules and seed data.
            // If a constraint is missing, this is the line that was supposed to add it.
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);


        }
        // Catalogue: Category -> Course -> Lesson (+ optional one Quiz per lesson).
        public DbSet<Category> Categories { get; set; }
        public DbSet<Course> Courses { get; set; }
        public DbSet<Lesson> Lessons { get; set; }

        // Student learning records: one enrollment per student/course, progress per lesson,
        // every quiz attempt, and the certificate issued when the course is fully completed.
        public DbSet<Enrollment> Enrollments { get; set; }
        public DbSet<LessonProgress> LessonProgresses { get; set; }
        public DbSet<Quiz> Quizzes { get; set; }
        public DbSet<QuizQuestion> QuizQuestions { get; set; }
        public DbSet<QuizAnswer> QuizAnswers { get; set; }
        public DbSet<QuizAttempt> QuizAttempts { get; set; }
        public DbSet<Certificate> Certificates { get; set; }

        // Social proof: course reviews (student -> course) and instructor reviews.
        public DbSet<Review> Reviews { get; set; }
        public DbSet<InstructorReview> InstructorReviews { get; set; }

        // Commerce: the payment ledger (with fee/net snapshots), coupons, withdrawals,
        // and the single PlatformSettings row (Id = 1) that holds commission/payout defaults.
        public DbSet<Payment> Payments { get; set; }
        public DbSet<Coupon> Coupons { get; set; }
        public DbSet<PayoutRequest> PayoutRequests { get; set; }
        public DbSet<PlatformSetting> PlatformSettings { get; set; }

        // Communication: per-course Q&A, announcements, in-app notifications, support tickets.
        public DbSet<DiscussionPost> DiscussionPosts { get; set; }
        public DbSet<DiscussionReply> DiscussionReplies { get; set; }
        public DbSet<CourseAnnouncement> CourseAnnouncements { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<SupportTicket> SupportTickets { get; set; }

    }
}
