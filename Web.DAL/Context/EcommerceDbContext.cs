using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Internal;
using Microsoft.Identity.Client.NativeInterop;
using System;
using System.Collections.Generic;
using System.Text;
using Web.DAL.Entites;

namespace Web.DAL.Context
{
    public class EcommerceDbContext: IdentityDbContext<User>
    {


        public EcommerceDbContext(DbContextOptions<EcommerceDbContext>options):base(options)
        {
            
        }
     
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(EcommerceDbContext).Assembly);


        }
        public DbSet<User> Users { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Course> Courses { get; set; }
        public DbSet<Lesson> Lessons { get; set; }
        public DbSet<Enrollment> Enrollments { get; set; }
        public DbSet<LessonProgress> LessonProgresses { get; set; }
        public DbSet<Review> Reviews { get; set; }
        public DbSet<Quiz> Quizzes { get; set; }
        public DbSet<QuizQuestion> QuizQuestions { get; set; }
        public DbSet<QuizAnswer> QuizAnswers { get; set; }
        public DbSet<QuizAttempt> QuizAttempts { get; set; }
        public DbSet<Payment> Payments { get; set; }
        public DbSet<PlatformSetting> PlatformSettings { get; set; }
        public DbSet<InstructorReview> InstructorReviews { get; set; }
        public DbSet<Coupon> Coupons { get; set; }
        public DbSet<PayoutRequest> PayoutRequests { get; set; }
        public DbSet<DiscussionPost> DiscussionPosts { get; set; }
        public DbSet<DiscussionReply> DiscussionReplies { get; set; }
        public DbSet<CourseAnnouncement> CourseAnnouncements { get; set; }
        public DbSet<Certificate> Certificates { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<SupportTicket> SupportTickets { get; set; }

    }
}
