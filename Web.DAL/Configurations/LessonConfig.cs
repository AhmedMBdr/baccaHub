using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;
using Web.DAL.Entities;
using Web.DAL.Enums;

namespace Web.DAL.Configurations
{
    public class LessonConfig : IEntityTypeConfiguration<Lesson>
    {
        public void Configure(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<Lesson> builder)
        {
            builder.HasKey(c => c.LessonId);

            builder.Property(c => c.Title).IsRequired().HasMaxLength(200);

            builder.Property(c => c.Content).IsRequired();

            builder.Property(c => c.VideoUrl).HasMaxLength(200);

            builder.Property(c => c.OrderNumber).IsRequired();
            builder.Property(c => c.IsFreePreview).HasDefaultValue(false);
            builder.Property(c => c.ApprovalStatus)
                .HasDefaultValue(ContentApprovalStatus.PendingApproval)
                .HasSentinel(ContentApprovalStatus.PendingApproval);
            builder.Property(c => c.RejectionReason).HasMaxLength(1000);
            //relation ---->Lesson&&Course

            builder.HasOne(c => c.Course).

                WithMany(c => c.Lessons).

                HasForeignKey(c => c.CourseId).

                OnDelete(DeleteBehavior.Cascade);
            //يمنع وجود درسين بنفس الاسم

            builder.HasIndex(l => new { l.CourseId, l.OrderNumber })
               .IsUnique();




        }
    }

}
